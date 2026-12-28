# **AppInsight SDK** 
*By Apptopia*

## **Overview**

The Appinsight SDK monitors how users interact with mobile applications by tracking time spent across all installed apps on their device. This data provides valuable insights into user engagement patterns and app usage behavior.

**Core functionality:**

* Collects de-identified usage statistics 
* Performs efficient background data collection every 2 hours  
* Securely stores data locally and transmits when connected

With the PACKAGE_USAGE_STATS permission, the Appinsight SDK collects and transmits device-level usage statistics. It focuses solely on high-level metrics like time spent and des not collects in-app content. The SDK is designed to not collect personal information.  The SDK employs WorkManager for optimized background collection, ensuring consistent data gathering while conserving system resources. For data integrity and efficiency, the SDK securely stores usage data locally and only transmits them to backend servers when a stable internet connection is available.

## **System Requirements**

* Android 7 or higher (minSdk=24)
* Permissions, merged from the SDK's own manifest (nothing to add to yours):
  * PACKAGE\_USAGE\_STATS: the user grants it in Settings > Usage access
  * INTERNET
  * ACCESS\_NETWORK\_STATE
  * READ\_PHONE\_STATE (optional)

*This README describes SDK 1.2.3. If your app runs 1.0.x, see [Updating from 1.0.x](#updating-from-10x).*

## **Installation**

Add our Maven repo to the list of repositories in the Gradle script:

```Groovy
repositories {
   google()
   mavenCentral()
   maven {
         url = uri("https://repo.apptopia.com/maven")
   }
}
```


**Add the SDK to your project:**

```
implementation 'com.appinsights:appinsights:1.2.3'
```

That one line is the whole dependency setup: the SDK brings its own dependencies (WorkManager, Kotlin coroutines, `core-ktx` and Google's Play Integrity library).

The Maven group can be different for your app: for some partners Apptopia publishes the SDK under a group and package of their own, and tells them which. In that case use your group in the line above and your package in the `import` lines below.

## **Partner config file**

The SDK is configured with one small binary file that Apptopia issues for your app. It replaces the `partnerId` and `partnerKey` strings of 1.0.x and carries your credentials and settings, encrypted and signed.

* **Treat it as a credential.** Keep it in your private repository, never in a public one, and ask us for a new file if it leaks.
* **Bundle it with your app**, in either place:
  * `src/main/res/raw/panel_config.bin`, opened with `resources.openRawResource(R.raw.panel_config)`
  * `src/main/assets/panel_config.bin`, opened with `assets.open("panel_config.bin")`

## **Implementation**

Initialize the SDK at application launch by calling PanelSDK.init() in your application's onCreate() method:

```
import com.appinsights.PanelSDK

PanelSDK.init(
    applicationContext,
    resources.openRawResource(R.raw.panel_config),   // The config file issued by Apptopia
    consent                                          // User consent for data collection
)

```

The SDK reads the file to the end and closes it. Call `init()` on every process start. It makes no network request.

The SDK assumes no consent until your app gives it, so pass the user's actual choice. If the user changes their consent during app usage, you must notify the SDK. Call this method every time the consent status changes.
```
import com.appinsights.PanelSDK

PanelSDK.setConsent(
    consent:Boolean
)

```


### **Best Practices for Initialization**

* Initialize Early: Call PanelSDK.init() as early as possible in your application lifecycle, preferably in Application.onCreate()

* Handle Permissions: Implement the `PACKAGE_USAGE_STATS` permission request in accordance with Google platform guidelines.

* Verify Installation: Optionally check the return state using `PanelSDK.getState(context)` after initialization


## **Error Handling**

The SDK implements internal error handling to prevent exceptions from propagating to the host application. Errors are handled silently within the SDK, with one exception: the config file.

`PanelSDK.init()` verifies the file on the thread you call it from and throws `IllegalArgumentException` with the reason when it rejects the file, in every build type. A rejection never depends on the device or the user, so a problem shows up the first time you launch a build. If you call `init()` in `Application.onCreate()`, catch the exception so that a wrong file cannot crash the app:

```
try {
    PanelSDK.init(applicationContext, resources.openRawResource(R.raw.panel_config), consent)
} catch (e: IllegalArgumentException) {
    Log.e("MyApp", "AppInsights config rejected: ${e.message}")
}
```

The most common reasons:

| Reason | Meaning | Fix |
|---|---|---|
| `APP_ID_MISMATCH` | This build's `applicationId` is not on the file | Ask Apptopia for a file that lists it |
| `MALFORMED` / `READ_FAILED` | Not a config file, or a damaged copy | Copy the original file again, as binary |
| `BAD_SIGNATURE` | The file was altered or was not issued by Apptopia | Use the file exactly as received |
| `SDK_TOO_OLD` | The file turns on something this SDK version does not have | Update the SDK to the version named in the message |

## **SDK Monitoring & Testing**

Monitor the SDK's state using PanelSDK.getState(context), which returns a PanelSDKState object with the following properties:

```
data class PanelSDKState(
    val initCompleted: Boolean,      // SDK initialization status
    val jobScheduled: Boolean,       // Background job scheduling status
    val permissionAcquired: Boolean, // Required permissions status
    val version: String,             // SDK library version
    val consent: Boolean,            // Current user consent status
    val configValid: Boolean,        // The SDK is running on a verified config file
    val configError: String?         // Why the last init() rejected its file, or null
)

```

For successful operation, all boolean properties should return true and `configError` should be null.

## **Updating from 1.0.x**

1. Ask Apptopia for the config file for your app and bundle it (see Partner config file).
2. Change the `init()` call: it takes the file instead of `partnerId` and `partnerKey`. The two-string `init()` no longer exists.
3. Change the SDK dependency line to version 1.2.3 (see Installation).
4. Catch `IllegalArgumentException` around `init()` (see Error Handling).

Devices already in the field switch over on the first `init()` with the file. No data is lost and no re-consent is needed: users who consented on an earlier version keep their consent.


## **Legal & License Information**

The Appinsight SDK is licensed under the following terms:

* **Usage License:** Apptopia grants you a license to access and use the SDK subject to the terms of the SDK License Agreement between you and Apptopia. 

* **Data Collection:** By implementing this SDK, you agree to comply with all applicable data protection and privacy laws in the jurisdictions in which you operate.

* **Restrictions:** You shall not:

  1. Access, use, distribute, or deploy the SDK, or any applications incorporating the SDK, outside the jurisdiction of the United States;

  2. Use the SDK to develop software, products or services that: (A) constitute, promote or are used primarily for activities which are illegal, violate the rights of third parties, are fraudulent or misleading, (B) could harm the name or reputation of Apptopia, (C) are directed to individuals under the age of 18; or (D) could harm, modify or misappropriate software or data on an end user’s computer, including but not limited to spyware, or other malicious programs or code, sends unsolicited email (“spam”), multi-level marketing proposals, hate materials, or contains content which is libelous, defamatory, obscene, pornographic, abusive or otherwise offensive; 

  3. Use the SDK in a manner that infringes third party intellectual property rights;

  4. Modify, create derivative works of, reverse engineer, reverse compile, or disassemble the SDK;

  5. Distribute, sell, lease, rent, lend, sublicense, or transfer any part of the SDK to any third party except as expressly provided herein;

  6. Use the SDK to create or facilitate the creation of any product or service that is competitive with the Services or Apptopia;

  7. Combine the SDK with other technology such that you restrict, impede, circumvent, compromise, impact the functionality of or charge for access to the SDK;

  8. Use the SDK to develop software to upload or otherwise transmit any material containing SDK viruses or other computer code, files, or programs designed to interrupt, destroy, or limit the functionality of any software or hardware

For detailed license terms or questions about usage rights, please see our Terms of Service, Data Usage Policy, or the SDK License Agreement between you and Apptopia. 

**Privacy Compliance**

* **Data Retention:** Usage data is retained according to our standard data retention policies and can be deleted upon request.

**User Consent:** Implementers must ensure proper user consent is obtained before enabling usage statistics collection.For additional information about our privacy practices, please refer to our Privacy Policy.

