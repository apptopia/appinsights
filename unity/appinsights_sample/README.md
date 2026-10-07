# AppInsights SDK — Unity sample

A minimal Unity project that shows how to call the **AppInsights (PanelSDK) Android SDK** from C#.
It is a demo of the integration steps, not a product: one scene, a few buttons, an on-screen log.

The SDK is Android-only. On other platforms and in the Unity Editor every call is a logged no-op.

## What the sample does

| Button / event | C# call | What happens natively |
|---|---|---|
| App start (`Awake`) | `AppInsights.Init(partnerId, partnerKey, consent)` | `PanelSDK.init(...)` |
| Consent toggle | `AppInsights.SetConsent(bool)` | `PanelSDK.setConsent(...)` |
| *Is usage access granted?* | `AppInsights.IsPermissionGranted()` | `PanelSDK.isPermissionGranted(...)` |
| *Open Usage Access settings* | `AppInsights.OpenUsageAccessSettings()` | starts `Settings.ACTION_USAGE_ACCESS_SETTINGS` |
| App regains focus / *Record permission update* | `AppInsights.RecordPermissionUpdate()` | `PanelSDK.recordPermissionUpdate(...)` |
| *Get state* | `AppInsights.GetStateJson()` | `PanelSDK.getState(...).toJson()` |

Data collection and upload are scheduled by the SDK itself (WorkManager). Nothing else is required.

## Requirements

* Unity 6.3 LTS (the project is pinned to 6000.3.25f1; other Unity 6 versions work, see the note on
  Gradle templates below). Android Build Support module installed.
* Android **Minimum API Level 24** or higher.
* Internet access at build time: Gradle downloads the SDK from `https://repo.apptopia.com/maven`.
* Partner ID and partner key from Apptopia. Put them in `Assets/Sample/AppInsightsSample.cs`
  (`PartnerId` / `PartnerKey`). Never commit real keys to a public repository.
* The package name is Unity's default, `com.DefaultCompany.appinsights_sample`. Change it in
  *Player > Android > Other Settings* if you want a different one.

## Run the sample

1. Open `unity/appinsights_sample` in Unity Hub.
2. Set your partner credentials in `Assets/Sample/AppInsightsSample.cs`.
3. *File > Build Profiles* (or *Build Settings*), switch to **Android**, *Build and Run* on a device.
   Or build headlessly (the menu item *AppInsights > Build sample APK* does the same):

   ```sh
   /path/to/Unity -batchmode -nographics -quit -projectPath . -buildTarget Android \
       -executeMethod SampleBuild.BuildAndroid -output Builds/appinsights_sample.apk [-abi arm64,x86_64]
   ```
4. On the device: toggle consent on, tap **Open Usage Access settings**, allow usage access for the
   sample app, return to the app. Tap **Get state**. A working setup shows
   `initCompleted`, `jobScheduled`, `permissionAcquired` and `consent` all `true` and `version` `1.0.10`.

## Add the SDK to your own Unity project

### 1. Copy the C# / Java files

Copy `Assets/AppInsights` into your project's `Assets` folder. It contains the C# facade
(`Runtime/AppInsights.cs`), the Java bridge (`Plugins/Android/AppInsightsBridge.java`) and an optional
editor helper. See `Assets/AppInsights/README.md`.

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
   implementation 'com.appinsights:appinsights:1.0.10'
   // The SDK's POM declares no dependencies; these are its runtime requirements.
   implementation 'androidx.work:work-runtime-ktx:2.7.1'
   implementation 'androidx.core:core-ktx:1.10.1'
   implementation 'org.jetbrains.kotlinx:kotlinx-coroutines-android:1.7.3'
   // AppInsights SDK - end
   ```

The two files shipped in this sample's `Assets/Plugins/Android` are exactly the Unity 6000.3.25f1
templates plus these blocks. Do not copy them into a project that uses a different Unity version;
generate your own templates as described and paste the marked blocks instead.

### 3. Minify (optional)

If **Minify** is enabled for your Android build, enable **Custom Proguard File** in Publishing Settings
and add the one rule from `Assets/Plugins/Android/proguard-user.txt` to the generated file. Unity reaches
the Java bridge only through JNI reflection, so without it R8 strips the bridge. Nothing else is needed:
the SDK classes are kept through the bridge's own references.

### 4. Initialize and handle consent

```csharp
void Awake()
{
    // Once per launch, as early as possible. Pass the user's current consent decision.
    AppInsights.Init("PUT_YOUR_PARTNER_ID", "PUT_YOUR_KEY", consent: userHasConsented);
}

void OnConsentChanged(bool consent)
{
    // Every time the user changes their decision.
    AppInsights.SetConsent(consent);
}
```

Calls are safe to make from Unity's main thread only. They return immediately and never throw; the
SDK does its work on a background thread, so `GetStateJson()` may lag a moment behind a call.

Persist the consent decision yourself (the sample uses `PlayerPrefs`). Calling `Init` again with the
same credentials refreshes the SDK's consent flag, so passing a stale `false` on the next launch
would withdraw consent.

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

Explain to the user why you ask for it, and declare the permission in the Google Play Console as
required by Play policy.

### 6. Verify

`AppInsights.GetStateJson()` returns, for example:

```json
{"initCompleted":true,"jobScheduled":true,"permissionAcquired":true,"version":"1.0.10","consent":true}
```

Tell your Apptopia contact once a test build is running so they can confirm data is arriving.

## Permissions added to your manifest

Merged automatically from the SDK's AAR: `PACKAGE_USAGE_STATS`, `INTERNET`, `ACCESS_NETWORK_STATE`,
`RECEIVE_BOOT_COMPLETED`, `READ_PHONE_STATE`.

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
Play Data safety form. Licence terms are in the main [README](../../README.md).

## Known limitations of this sample

* Android only; no iOS SDK exists.
* UI uses legacy IMGUI on purpose (no prefabs, no packages) to keep the integration code readable.
* `Assets/Sample/Editor/SampleBuild.cs` exists only for headless builds of this sample; it is not
  part of the integration.
