using System.Linq;
using UnityEditor;
using UnityEngine.Rendering;

// Project settings every web build needs, checked whenever the editor loads scripts: before any build, from the editor
// or build_webgl.py. A setting is only changed when it's missing, so ProjectSettings.asset changes once.
// - WebGPU first, WebGL 2 as the fallback. VFX Graph (the torch fire) runs on compute shaders, which WebGL 2 lacks, so
//   it's skipped there ("Invalid VFX Particle System"). Browsers without WebGPU still run the game, without those effects.
// - -lembind. App UI, which the Behavior package pulls in, ships a web library (libAppUITextMateLib.a) written against
//   Emscripten's embind, which Unity doesn't link on its own: the link fails with undefined _embind_* and _emval_*
//   symbols. The two functions it needs that this Emscripten no longer has are in Assets/Plugins/WebGL/EmvalCompat.jslib.
[InitializeOnLoad]
internal static class WebBuildSetup
{
    private static readonly GraphicsDeviceType[] k_Apis = { GraphicsDeviceType.WebGPU, GraphicsDeviceType.OpenGLES3 };
    private const string k_Embind = "-lembind";

    static WebBuildSetup()
    {
        if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.WebGL)
            || !PlayerSettings.GetGraphicsAPIs(BuildTarget.WebGL).Contains(GraphicsDeviceType.WebGPU))
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, k_Apis);
        }
        string args = PlayerSettings.WebGL.emscriptenArgs ?? "";
        if (!args.Contains(k_Embind)) PlayerSettings.WebGL.emscriptenArgs = (args + " " + k_Embind).Trim();
    }
}
