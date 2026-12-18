using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WindowsBuild
{
    [MenuItem("Tools/Land of Ice/Build Windows x64")]
    public static void Build()
    {
        const string output = "Builds/Windows/Land of Ice.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/WinterValley.unity" },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"Windows build failed: {report.summary.result}, {report.summary.totalErrors} errors");
        Debug.Log($"Windows build ready: {report.summary.outputPath} ({report.summary.totalSize} bytes)");
    }
}
