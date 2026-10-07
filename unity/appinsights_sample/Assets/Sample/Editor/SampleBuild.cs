using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the sample APK from the menu or from the command line, e.g.
///
///   Unity -batchmode -nographics -quit -projectPath . -buildTarget Android \
///         -executeMethod SampleBuild.BuildAndroid -output Builds/appinsights_sample.apk [-abi arm64,x86_64] [-development]
///
/// The default ABI is arm64 (what devices and Google Play need); add x86_64 to run on an emulator.
/// -development makes a debuggable build, which also enables the SDK's own logcat output (tag PanelSDK).
/// Not needed for integrating the SDK; it only exists so the sample can be built headlessly.
/// </summary>
public static class SampleBuild
{
    private const string Scene = "Assets/Sample/SampleScene.unity";
    private const string DefaultOutput = "Builds/appinsights_sample.apk";

    [MenuItem("AppInsights/Build sample APK")]
    public static void BuildAndroidFromMenu()
    {
        Build(DefaultOutput, AndroidArchitecture.ARM64, false);
    }

    public static void BuildAndroid()
    {
        string output = DefaultOutput;
        AndroidArchitecture abis = AndroidArchitecture.ARM64;
        bool development = false;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-output" && i + 1 < args.Length) output = args[i + 1];
            if (args[i] == "-abi" && i + 1 < args.Length) abis = ParseAbis(args[i + 1]);
            if (args[i] == "-development") development = true;
        }

        BuildResult result = Build(output, abis, development);
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(result == BuildResult.Succeeded ? 0 : 1);
        }
    }

    private static AndroidArchitecture ParseAbis(string list)
    {
        AndroidArchitecture result = AndroidArchitecture.None;
        foreach (string abi in list.Split(','))
        {
            switch (abi.Trim().ToLowerInvariant())
            {
                case "arm64": result |= AndroidArchitecture.ARM64; break;
                case "armv7": result |= AndroidArchitecture.ARMv7; break;
                case "x86_64": result |= AndroidArchitecture.X86_64; break;
                default: throw new ArgumentException("Unknown ABI: " + abi);
            }
        }
        return result == AndroidArchitecture.None ? AndroidArchitecture.ARM64 : result;
    }

    private static BuildResult Build(string output, AndroidArchitecture abis, bool development)
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = abis;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

        var options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = output,
            target = BuildTarget.Android,
            options = development ? BuildOptions.Development : BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log("[AppInsights] Build " + summary.result + ": " + summary.outputPath
                  + " (" + summary.totalSize / (1024 * 1024) + " MB, " + summary.totalErrors + " errors)");
        return summary.result;
    }
}
