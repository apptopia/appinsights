# AppInsights for Unity (drop-in folder)

Copy this whole `AppInsights` folder into the `Assets` folder of your Unity project, then follow
the Gradle steps in [`../../README.md`](../../README.md).

| File | Purpose |
|---|---|
| `Runtime/AppInsights.cs` | C# API you call from your game: `Init`, `SetConsent`, `IsPermissionGranted`, `OpenUsageAccessSettings`, `RecordPermissionUpdate`, `GetStateJson`, `IsConfigValid`, `GetConfigError`. No-op outside Android. |
| `Plugins/Android/AppInsightsBridge.java` | Java bridge compiled by Unity into your Android build. Forwards each call to the native `com.appinsights.PanelSDK`. |
| `Editor/AppInsightsSampleSetup.cs` | Optional editor helper that keeps Android *Minimum API Level* at 24 or higher. Delete it if you prefer to manage Player Settings yourself. |

Your partner config file is not in this folder either: it goes to `Assets/StreamingAssets/panel_config.bin`.

The SDK itself is **not** in this folder. Gradle downloads it from Apptopia's Maven repository
using the `mainTemplate.gradle` / `settingsTemplate.gradle` entries described in the sample README.
