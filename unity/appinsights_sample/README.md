# AppInsights SDK — Unity sample

A minimal Unity project that shows how to call the **AppInsights (PanelSDK) Android SDK 1.2.3** from C#.
It is a demo of the integration steps, not a product: one scene, a few buttons, an on-screen log.

The SDK is Android-only. On other platforms and in the Unity Editor every call is a logged no-op.

## What the sample does

| Button / event | C# call | What happens natively |
|---|---|---|
| App start (`Awake`) | `AppInsights.Init(consent)` | `PanelSDK.init(context, <StreamingAssets/panel_config.bin>, consent)` |
| Consent toggle | `AppInsights.SetConsent(bool)` | `PanelSDK.setConsent(...)` |
| *Is usage access granted?* | `AppInsights.IsPermissionGranted()` | `PanelSDK.isPermissionGranted(...)` |
| *Open Usage Access settings* | `AppInsights.OpenUsageAccessSettings()` | starts `Settings.ACTION_USAGE_ACCESS_SETTINGS` |
| App regains focus / *Record permission update* | `AppInsights.RecordPermissionUpdate()` | `PanelSDK.recordPermissionUpdate(...)` |
| *Get state* | `AppInsights.GetStateJson()`, `IsConfigValid()`, `GetConfigError()` | `PanelSDK.getState(...)` |

Data collection and upload are scheduled by the SDK itself (WorkManager). Nothing else is required.

## Requirements

* Unity 6.3 LTS (the project is pinned to 6000.3.25f1; other Unity 6 versions work, see the note on
  Gradle templates below). Android Build Support module installed.
* Android **Minimum API Level 24** or higher.
* Internet access at build time: Gradle downloads the SDK from `https://repo.apptopia.com/maven`.
* The **partner config file** Apptopia issues for your package name (a small binary file; since SDK
  1.1.0 it replaces the partner ID and key strings). Copy it to
  `Assets/StreamingAssets/panel_config.bin`. It is a credential: `.gitignore` keeps it out of this
  repository, keep it out of any public one.
* The package name is Unity's default, `com.DefaultCompany.appinsights_sample`. The config file must
  list it. If you change it in *Player > Android > Other Settings*, ask for a file that lists the new one.

## Run the sample

1. Open `unity/appinsights_sample` in Unity Hub.
2. Copy your config file to `Assets/StreamingAssets/panel_config.bin`.
3. *File > Build Profiles* (or *Build Settings*), switch to **Android**, *Build and Run* on a device.
   Or build headlessly (the menu item *AppInsights > Build sample APK* does the same):

   ```sh
   /path/to/Unity -batchmode -nographics -quit -projectPath . -buildTarget Android \
       -executeMethod SampleBuild.BuildAndroid -output Builds/appinsights_sample.apk [-abi arm64,x86_64]
   ```
4. On the device: toggle consent on, tap **Open Usage Access settings**, allow usage access for the
   sample app, return to the app. Tap **Get state**. A working setup shows
   `initCompleted`, `jobScheduled`, `permissionAcquired`, `consent` and `configValid` all `true`,
   `version` `1.2.3` and `configError=none`. A rejected file shows its reason in red at the top.

## Add the SDK to your own Unity project

### 1. Copy the C# / Java files

Copy `Assets/AppInsights` into your project's `Assets` folder. It contains the C# facade
(`Runtime/AppInsights.cs`), the Java bridge (`Plugins/Android/AppInsightsBridge.java`) and an optional
editor helper. See `Assets/AppInsights/README.md`.

Copy the partner config file to `Assets/StreamingAssets/panel_config.bin` (create the folder if needed;
Unity packs it into the APK's `assets`). The file is bound to your package name(s): tell Apptopia every
package name you build, including development variants.

### 2. Add the Maven repository and dependencies (Gradle templates)

The SDK is a Maven artifact, so Unity's generated Gradle project must know the repository and the
dependencies. Unity does this through *Gradle templates*:

1. *Edit > Project Settings > Player > Android > Publishing Settings*.
2. Enable **Custom Main Gradle Template** and **Custom Gradle Settings Template**. Unity creates
   `Assets/Plugins/Android/mainTemplate.gradle` and `Assets/Plugins/Android/settingsTemplate.gradle`
   matching *your* Unity version.
3. In `settingsTemplate.gradle`, inside `dependencyResolutionManagement { repositories { ... } }`, add:

   ```groovy
   // AppInsights SDK - begin
   maven { url 'https://repo.apptopia.com/maven' }
   // AppInsights SDK - end
   ```

4. In `mainTemplate.gradle`, inside `dependencies { ... }` (before `**DEPS**`), add:

   ```groovy
   // AppInsights SDK - begin
   implementation '<your group>:appinsights:1.2.3'
   // AppInsights SDK - end
   ```

   Apptopia publishes the SDK under a Maven group per partner and tells you yours (the sample uses
   the default, `com.appinsights`). That one line is all: the SDK's POM brings WorkManager, Kotlin
   coroutines, `core-ktx`, Google's Play Integrity library and the Kotlin stdlib transitively. If your
   project still has the old monolithic `com.google.android.play:core` (some older Google Play plugins
   for Unity add it), move to its split successors first; it clashes with Play Integrity's
   `core-common` with duplicate-class errors.

The two files shipped in this sample's `Assets/Plugins/Android` are exactly the Unity 6000.3.25f1
templates plus these blocks. Do not copy them into a project that uses a different Unity version;
generate your own templates as described and paste the marked blocks instead.

### 3. Minify (optional)

If **Minify** is enabled for your Android build, enable **Custom Proguard File** in Publishing Settings
and add the one rule from `Assets/Plugins/Android/proguard-user.txt` to the generated file. Unity reaches
the Java bridge only through JNI reflection, so without it R8 strips the bridge. Nothing else is needed:
the SDK ships its own keep rules in its AAR.

### 4. Initialize and handle consent

```csharp
void Awake()
{
    // Once per launch, as early as possible. Pass the user's current consent decision.
    string error = AppInsights.Init(consent: userHasConsented);   // reads StreamingAssets/panel_config.bin
    if (error != null)
    {
        // The SDK rejected the config file, e.g. "APP_ID_MISMATCH: issued for [...], host application id is ...".
        // Also logged as an error. Whether a file is accepted depends only on the file, the package name and
        // the SDK version, never on the device: launch every build variant once before you release it.
    }
}

void OnConsentChanged(bool consent)
{
    // Every time the user changes their decision.
    AppInsights.SetConsent(consent);
}
```

Calls are safe to make from Unity's main thread only. They return immediately and never throw; the
SDK does its work on a background thread, so `GetStateJson()` may lag a moment behind a call.

Other ways to hand over the file: `AppInsights.Init(consent, "other_name.bin")` for a different name
under StreamingAssets, or `AppInsights.Init(consent, bytes)` with the file's bytes, e.g. from a
`TextAsset` (rename the file to `panel_config.bytes` and pass `textAsset.bytes`). Use the bytes form if
your build turns on *Split Application Binary*, which moves StreamingAssets out of the APK.

Persist the consent decision yourself (the sample uses `PlayerPrefs`). A repeat `Init` refreshes the
SDK's consent flag, so passing a stale `false` on the next launch would withdraw consent. Since SDK 1.2.3
the SDK assumes no consent until you give it, through `Init` or a later `SetConsent` (a `SetConsent`
before the first `Init` is ignored).

### 5. Usage access permission

The SDK reads app-usage statistics, which needs the special `PACKAGE_USAGE_STATS` permission. It
cannot be requested with a normal runtime-permission dialog; the user grants it in system Settings:

```csharp
if (!AppInsights.IsPermissionGranted())
{
    AppInsights.OpenUsageAccessSettings();   // app goes to background
}

void OnApplicationFocus(bool hasFocus)
{
    if (hasFocus) AppInsights.RecordPermissionUpdate();   // tell the SDK to re-check
}
```

`RecordPermissionUpdate` is safe to call on every focus change: since 1.2.3 the SDK records only a
change of the Usage access state.

Explain to the user why you ask for it, and declare the permission in the Google Play Console as
required by Play policy.

### 6. Verify

`AppInsights.GetStateJson()` returns, for example:

```json
{"initCompleted":true,"jobScheduled":true,"permissionAcquired":true,"version":"1.2.3","consent":true}
```

and `AppInsights.IsConfigValid()` returns `true` with `AppInsights.GetConfigError()` `null`.

Tell your Apptopia contact once a test build is running so they can confirm data is arriving.

## Permissions added to your manifest

Merged automatically from the SDK's AAR: `PACKAGE_USAGE_STATS`, `INTERNET`, `ACCESS_NETWORK_STATE`,
`READ_PHONE_STATE`, plus what AndroidX WorkManager declares for its own scheduling
(`RECEIVE_BOOT_COMPLETED`, `WAKE_LOCK`, `FOREGROUND_SERVICE`). The optional SDK features Apptopia can turn
on in your config file (network and storage usage, device profile) need no additional permission.

`READ_PHONE_STATE` is optional (used only for the cellular network type, and only if already granted).
To remove it, enable **Custom Main Manifest** in Publishing Settings and add to
`Assets/Plugins/Android/AndroidManifest.xml`:

```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android"
          xmlns:tools="http://schemas.android.com/tools">
    <uses-permission android:name="android.permission.READ_PHONE_STATE" tools:node="remove" />
    ...
</manifest>
```

## Data collection and licence

Read the [data collection disclosure](../../DATA_COLLECTION_EXTERNAL.md) for your privacy policy and
Play Data safety form. What your config file turns on (Play Integrity is on by default; network usage,
storage usage and the device profile are off unless agreed with Apptopia) changes what you must disclose. Licence terms are in the main [README](../../README.md).

## Known limitations of this sample

* Android only; no iOS SDK exists.
* UI uses legacy IMGUI on purpose (no prefabs, no packages) to keep the integration code readable.
* `Assets/Sample/Editor/SampleBuild.cs` exists only for headless builds of this sample; it is not
  part of the integration.
