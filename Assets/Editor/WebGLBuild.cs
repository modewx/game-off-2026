using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Batch web build, run by build_webgl.py at the project root (see its --help). Builds with the Letterbox template in
// Assets/WebGLTemplates, whose aspect ratio and Esc options are template variables. The template, its variables and the
// compression are set for this build only: the player settings they replace are put back afterwards.
internal static class WebGLBuild
{
    private const string k_Template = "PROJECT:Letterbox";
    private const string k_Aspect = "ASPECT_RATIO";
    private const string k_DisableEscExit = "DISABLE_ESC_EXIT";

    // -executeMethod WebGLBuild.Build -webglOut <dir> [-webglAspect 16:9] [-webglDisableEscExit] [-webglDev] [-webglScenes a;b]
    //   [-webglCompression gzip|brotli|disabled [-webglNoFallback]]
    private static void Build()
    {
        string[] args = Environment.GetCommandLineArgs();
        string output = Arg(args, "-webglOut") ?? "Builds/WebGL";
        string[] scenes = Arg(args, "-webglScenes")?.Split(';', StringSplitOptions.RemoveEmptyEntries)
            ?? EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length == 0)
        {
            Debug.LogError("[WebGLBuild] No scenes to build: none are enabled in Build Settings and none were given.");
            EditorApplication.Exit(1);
            return;
        }

        string template = PlayerSettings.WebGL.template;
        string aspect = PlayerSettings.GetTemplateCustomValue(k_Aspect) ?? "";
        string disableEscExit = PlayerSettings.GetTemplateCustomValue(k_DisableEscExit) ?? "";
        WebGLCompressionFormat compression = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        BuildReport report;
        try
        {
            PlayerSettings.WebGL.template = k_Template;
            PlayerSettings.SetTemplateCustomValue(k_Aspect, Arg(args, "-webglAspect") ?? "");
            PlayerSettings.SetTemplateCustomValue(k_DisableEscExit, args.Contains("-webglDisableEscExit") ? "true" : "false");
            // the fallback lets compressed files load on hosts that don't send Content-Encoding (Brotli on itch.io)
            if (Arg(args, "-webglCompression") is string format)
            {
                PlayerSettings.WebGL.compressionFormat = Enum.Parse<WebGLCompressionFormat>(format, true);
                PlayerSettings.WebGL.decompressionFallback = !args.Contains("-webglNoFallback");
            }
            Debug.Log($"[WebGLBuild] Building {string.Join(", ", scenes)} to {output}, aspect " +
                      $"{PlayerSettings.GetTemplateCustomValue(k_Aspect)}, Esc exits fullscreen: {!args.Contains("-webglDisableEscExit")}, " +
                      $"{PlayerSettings.WebGL.compressionFormat} compression, decompression fallback: {PlayerSettings.WebGL.decompressionFallback}.");
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = output, target = BuildTarget.WebGL,
                options = args.Contains("-webglDev") ? BuildOptions.Development : BuildOptions.None,
            });
        }
        finally
        {
            PlayerSettings.WebGL.template = template;
            PlayerSettings.SetTemplateCustomValue(k_Aspect, aspect);
            PlayerSettings.SetTemplateCustomValue(k_DisableEscExit, disableEscExit);
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
        }

        BuildSummary summary = report.summary;
        Debug.Log($"[WebGLBuild] {summary.result} in {summary.totalTime.TotalSeconds:0}s, " +
                  $"{summary.totalSize / 1048576f:0.0} MB, {summary.totalErrors} errors.");
        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // The value after a -name argument, or null.
    private static string Arg(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
