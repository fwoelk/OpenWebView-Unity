using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class AndroidBuild
{
    // Usage: -executeMethod AndroidBuild.Build -buildOutput <path.apk> [-buildScenes "a.unity,b.unity"]
    public static void Build()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-buildOutput");
        string output = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Builds/OpenWebView.apk";

        // Optional explicit scene list. The player boots into the FIRST enabled scene, so building a
        // specific scene (e.g. the demo) shouldn't require editing EditorBuildSettings.
        int s = Array.IndexOf(args, "-buildScenes");
        string[] scenes = s >= 0 && s + 1 < args.Length
            ? args[s + 1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            : EditorBuildSettings.scenes.Where(sc => sc.enabled).Select(sc => sc.path).ToArray();

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
