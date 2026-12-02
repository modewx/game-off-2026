#!/usr/bin/env python3
"""Build the game for the web (WebGL) with Unity in batch mode.

Uses the Letterbox template (Assets/WebGLTemplates/Letterbox): the game keeps a fixed aspect ratio with black bars,
and the key left of 1 (` on a US keyboard) toggles fullscreen. Close the Unity editor first: batch mode can't open
a project that's already open. Each build gets its own dated folder, and is also zipped next to it, ready to upload
to itch.io.

examples:
  python build_webgl.py                                   16:9, Esc leaves fullscreen as usual
  python build_webgl.py --aspect 4:3 --disable-esc-exit
  python build_webgl.py --aspect free --dev --scene StoryComplexScene --out Builds/WebGL-dev
"""

import argparse
import os
import re
import shutil
import subprocess
import sys
import time
from pathlib import Path

PROJECT = Path(__file__).resolve().parent
HUB = Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "Unity" / "Hub" / "Editor"
LOG = PROJECT / "Logs" / "WebGLBuild.log"
# the log lines shown without --verbose
SHOWN = re.compile(r"\[WebGLBuild\]|error CS\d+|Exception|compiler errors|executeMethod|Aborting batchmode|another Unity instance")


def aspect(text):
    """argparse type: 16:9, 16/9, 16x9, 1.6 or free."""
    text = text.strip().lower()
    if text == "free":
        return text
    match = re.fullmatch(r"(\d+(?:\.\d+)?)(?:[:/x](\d+(?:\.\d+)?))?", text)
    if not match or float(match[1]) <= 0 or float(match[2] or 1) <= 0:
        raise argparse.ArgumentTypeError(f"'{text}' isn't an aspect ratio like 16:9, 1.6 or free")
    return re.sub("[/x]", ":", text)


def scene(name):
    """argparse type: a scene path, or just its name when that's unique under Assets."""
    if (PROJECT / name).is_file():
        return Path(name).as_posix()
    found = sorted(PROJECT.glob(f"Assets/**/{Path(name).stem}.unity"))
    if len(found) != 1:
        raise argparse.ArgumentTypeError(f"{len(found)} scenes named '{Path(name).stem}' under Assets")
    return found[0].relative_to(PROJECT).as_posix()


def project_version():
    text = (PROJECT / "ProjectSettings" / "ProjectVersion.txt").read_text()
    return re.search(r"m_EditorVersion: (\S+)", text)[1]


def find_unity(choice):
    """Unity.exe from --unity (an installed version or a path), else the project's own version."""
    exe = Path(choice) if choice and Path(choice).is_file() else HUB / (choice or project_version()) / "Editor" / "Unity.exe"
    version = exe.parent.parent.name
    if not exe.is_file():
        sys.exit(f"No Unity at {exe}. Pass --unity with an installed version or the path to Unity.exe.")
    if not (exe.parent / "Data" / "PlaybackEngines" / "WebGLSupport").is_dir():
        others = [p.name for p in HUB.glob("*") if (p / "Editor" / "Data" / "PlaybackEngines" / "WebGLSupport").is_dir()]
        sys.exit(f"Unity {version} has no WebGL Build Support: add it in Unity Hub (Installs > {version} > Manage > Add modules)"
                 + (f", or build with --unity {others[-1]}." if others else "."))
    if version != project_version():
        print(f"warning: the project is on Unity {project_version()}, building with {version} may reimport it "
              "and rewrites ProjectSettings/ProjectVersion.txt.")
    return exe


def editor_open():
    """Unity holds Temp/UnityLockfile open, exclusively on Windows, while the project is open."""
    lock = PROJECT / "Temp" / "UnityLockfile"
    if not lock.exists():
        return False
    try:
        with open(lock, "a"):
            return False
    except PermissionError:
        return True


def run(command, verbose):
    """Runs Unity, echoing its log as it grows. Returns Unity's exit code."""
    LOG.unlink(missing_ok=True)
    unity = subprocess.Popen(command)
    start = quiet_since = time.monotonic()
    read, pending = 0, ""
    try:
        while True:
            done = unity.poll() is not None
            if LOG.exists():
                with open(LOG, "rb") as log:
                    log.seek(read)
                    data = log.read()
                read += len(data)
                *lines, pending = (pending + data.decode("utf-8", "replace")).split("\n")
                for line in lines:
                    if verbose or SHOWN.search(line):
                        print(line.rstrip())
                        quiet_since = time.monotonic()
            if done:
                return unity.returncode
            if time.monotonic() - quiet_since > 30:
                elapsed = int(time.monotonic() - start)
                print(f"  ... still building ({elapsed // 60}m{elapsed % 60:02d}s)")
                quiet_since = time.monotonic()
            time.sleep(0.5)
    except KeyboardInterrupt:
        unity.terminate()
        sys.exit("Stopped.")


def commit():
    """The checked out commit's short hash, or None outside git."""
    try:
        return subprocess.run(["git", "rev-parse", "--short", "HEAD"], cwd=PROJECT, capture_output=True, text=True,
                              check=True).stdout.strip()
    except (OSError, subprocess.CalledProcessError):
        return None


def zip_build(out):
    """Zips the build next to its folder, e.g. Builds/WebGL-20261202-1530-8ad11e8.zip, with index.html at the root as
    itch.io wants."""
    name = "-".join(filter(None, [out.name, commit()]))
    archive = Path(shutil.make_archive(str(out.parent / name), "zip", out))
    print(f"Zipped to {archive} ({archive.stat().st_size / 2**20:.1f} MB)")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--aspect", type=aspect, default="16:9",
                        help="canvas aspect ratio: 16:9, 4:3, 1.6, or free to fill the page (default 16:9)")
    parser.add_argument("--disable-esc-exit", action="store_true",
                        help="keep Esc for the game while fullscreen; holding Esc still exits. Works in Chrome and Edge "
                             "when the game is the page itself, not inside an iframe (such as an itch.io embed)")
    parser.add_argument("--out", type=Path, default=PROJECT / "Builds" / f"WebGL-{time.strftime('%Y%m%d-%H%M')}",
                        help="output folder (default Builds/WebGL-<date>-<time>, e.g. Builds/WebGL-20261202-1530)")
    parser.add_argument("--scene", type=scene, action="append",
                        help="scene to build, by path or name; repeat for more (default: the enabled scenes in Build Settings)")
    parser.add_argument("--dev", action="store_true", help="development build")
    parser.add_argument("--compression", choices=["gzip", "brotli", "disabled"], default="gzip",
                        help="file compression (default gzip). Brotli is smallest, but without the fallback it only loads "
                             "where the host sends Content-Encoding: br, which itch.io doesn't")
    parser.add_argument("--no-fallback", action="store_true",
                        help="leave out the loader's own decompressor: a bit smaller and quicker to start, but compressed "
                             "files then only load on hosts that send Content-Encoding headers (serve_webgl.py does)")
    parser.add_argument("--no-zip", action="store_true", help="skip zipping the build")
    parser.add_argument("--unity", help="Unity version or path to Unity.exe (default: the project's version)")
    parser.add_argument("-v", "--verbose", action="store_true", help="print Unity's whole log")
    args = parser.parse_args()

    unity = find_unity(args.unity)
    if editor_open():
        sys.exit("The project is open in the Unity editor. Close it first: batch mode can't open a project that's already open.")
    out = args.out.resolve()
    command = [str(unity), "-batchmode", "-quit", "-projectPath", str(PROJECT), "-buildTarget", "WebGL",
               "-executeMethod", "WebGLBuild.Build", "-logFile", str(LOG), "-webglOut", str(out), "-webglAspect", args.aspect]
    if args.scene:
        command += ["-webglScenes", ";".join(args.scene)]
    if args.disable_esc_exit:
        command.append("-webglDisableEscExit")
    if args.dev:
        command.append("-webglDev")
    command += ["-webglCompression", args.compression]
    if args.no_fallback:
        command.append("-webglNoFallback")

    print(f"Building with {unity} (log: {LOG})")
    code = run(command, args.verbose)
    if code:
        sys.exit(f"Build failed (exit code {code}). Full log: {LOG}")
    print(f"Built to {out}")
    if not args.no_zip:
        zip_build(out)


if __name__ == "__main__":
    main()
