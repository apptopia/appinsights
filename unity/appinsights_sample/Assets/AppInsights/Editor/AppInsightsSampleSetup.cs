using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps the Android Player Settings compatible with the AppInsights SDK every time the
/// project is opened or scripts are reloaded. Only one setting matters: Minimum API Level
/// must be 24 or higher (the SDK's AAR declares minSdk 24; a lower value fails the manifest
/// merge). In your own project you can drop this file and set the value by hand in
/// Edit > Project Settings > Player > Android > Other Settings.
/// </summary>
internal static class AppInsightsSampleSetup
{
    private const int MinSdk = 24;

    [InitializeOnLoadMethod]
    private static void Apply()
    {
        if ((int)PlayerSettings.Android.minSdkVersion < MinSdk)
        {
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinSdk;
            Debug.Log("[AppInsights] Android Minimum API Level raised to " + MinSdk + " (required by the SDK).");
        }
    }
}
