#!/usr/bin/env python3
"""Serve a WebGL build on localhost to test it.

Opening index.html straight from disk fails in most browsers, which block the Unity loader's requests from file://
pages. Unity's compressed files (.br, .gz) also need the server to say how they're compressed (Content-Encoding),
which plain static servers such as python -m http.server don't do.

examples:
  python serve_webgl.py                       serves the newest build in Builds at http://localhost:8000
  python serve_webgl.py --open --port 9000
  python serve_webgl.py --dir Builds/WebGL-dev --host 0.0.0.0     reachable from a phone on the same network

Needs Flask (python -m pip install flask). Browsers that won't take Brotli over plain http, such as Firefox, also need
python -m pip install brotli: the server then unpacks .br files itself.
"""

import argparse
import gzip
import sys
import threading
import webbrowser
from pathlib import Path

try:
    from flask import Flask, Response, abort, request, send_file
    from werkzeug.security import safe_join
except ImportError:
    sys.exit("Flask isn't installed: python -m pip install flask")
try:
    import brotli
except ImportError:
    brotli = None

PROJECT = Path(__file__).resolve().parent
# explicit, since Windows' registry can map .js to text/plain, and browsers only stream wasm served as application/wasm
TYPES = {".html": "text/html", ".js": "application/javascript", ".wasm": "application/wasm", ".css": "text/css",
         ".json": "application/json", ".png": "image/png", ".ico": "image/x-icon"}
ENCODINGS = {".br": "br", ".gz": "gzip"}


def newest_build(folder):
    """The folder if it's a build, else the build in it made last, since build_webgl.py dates each one."""
    builds = [index.parent for index in folder.glob("*/index.html")]
    if (folder / "index.html").is_file() or not builds:
        return folder
    return max(builds, key=lambda build: (build / "index.html").stat().st_mtime)


def create_app(root):
    app = Flask(__name__, static_folder=None)

    @app.get("/", defaults={"path": ""})
    @app.get("/<path:path>")
    def serve(path):
        joined = safe_join(str(root), path)
        file = Path(joined) if joined else None
        if file and file.is_dir():
            file = file / "index.html"
        if not file or not file.is_file():
            abort(404)
        encoding = ENCODINGS.get(file.suffix)
        # Build/game.wasm.br is a .wasm file to the browser
        mimetype = TYPES.get(Path(file.stem).suffix if encoding else file.suffix, "application/octet-stream")
        if not encoding:
            return send_file(file, mimetype=mimetype)
        if request.accept_encodings.quality(encoding) > 0:
            response = send_file(file, mimetype=mimetype)
            response.headers["Content-Encoding"] = encoding
            return response
        # the browser won't decode this itself: unpack it here
        if encoding == "gzip":
            return Response(gzip.decompress(file.read_bytes()), mimetype=mimetype)
        if brotli:
            return Response(brotli.decompress(file.read_bytes()), mimetype=mimetype)
        message = f"{path} is Brotli-compressed, and this browser won't take Brotli over http. " \
                  "Use Chrome or Edge, or run python -m pip install brotli and restart the server."
        app.logger.error(message)
        return Response(message, 501, mimetype="text/plain")

    # each rebuild shows on reload, and Unity's loader skips its IndexedDB cache
    @app.after_request
    def no_cache(response):
        response.headers["Cache-Control"] = "no-store"
        return response

    return app


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--dir", type=Path, default=PROJECT / "Builds",
                        help="build folder, or a folder of builds to serve the newest of (default Builds)")
    parser.add_argument("--port", type=int, default=8000, help="port (default 8000)")
    parser.add_argument("--host", default="127.0.0.1",
                        help="address to listen on (default 127.0.0.1, this computer only); 0.0.0.0 opens it to your network")
    parser.add_argument("--open", action="store_true", help="open the game in your default browser")
    args = parser.parse_args()

    root = newest_build(args.dir.resolve())
    if not (root / "index.html").is_file():
        sys.exit(f"No build at {root}: run python build_webgl.py first, or pass --dir.")
    url = f"http://localhost:{args.port}/"
    print(f"Serving {root} at {url} (Ctrl+C to stop)")
    if args.open:
        threading.Timer(1, webbrowser.open, [url]).start()
    create_app(root).run(host=args.host, port=args.port)


if __name__ == "__main__":
    main()
