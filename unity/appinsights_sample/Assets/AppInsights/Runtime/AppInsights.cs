using System;
using UnityEngine;

/// <summary>
/// C# facade over the AppInsights (PanelSDK) Android SDK.
///
/// Every method is a thin pass-through to <c>appinsights.unity.AppInsightsBridge</c>
/// (see Plugins/Android/AppInsightsBridge.java), which in turn calls the native
/// <c>com.appinsights.PanelSDK</c> singleton. All calls return immediately; the SDK does
/// its work on its own background thread and via WorkManager jobs, so a state read right
/// after a call may not reflect it yet.
///
/// Call these methods from Unity's main thread. They never throw: a failing Java call is
/// logged as a warning and the method returns its fallback value.
/// On non-Android platforms and in the Editor every method is a logged no-op.
/// </summary>
public static class AppInsights
{
    /// <summary>Fully-qualified name of the Java bridge class.</summary>
    private const string BridgeClass = "appinsights.unity.AppInsightsBridge";

    private const string Tag = "[AppInsights] ";

    /// <summary>
    /// Initializes the SDK. Call once per app launch, as early as possible (for example in
    /// the Awake() of a script in your first scene). Safe to call again; repeated calls with
    /// the same credentials only refresh the consent flag, so always pass the user's current
    /// decision.
    /// </summary>
    /// <param name="partnerId">Partner ID provided by Apptopia.</param>
    /// <param name="partnerKey">Partner key provided by Apptopia.</param>
    /// <param name="consent">Whether the user has consented to data collection.</param>
    public static void Init(string partnerId, string partnerKey, bool consent)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var context = GetContext())
            {
                if (context == null) return;
                Bridge.CallStatic("init", context, partnerId, partnerKey, consent);
            }
        }
        catch (Exception e)
        {
            Fail(nameof(Init), e);
        }
#else
        NotAvailable(nameof(Init));
#endif
    }

    /// <summary>
    /// Reports a change of the user's consent. Call every time consent changes.
    /// Must be called after <see cref="Init"/>.
    /// </summary>
    public static void SetConsent(bool consent)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            Bridge.CallStatic("setConsent", consent);
        }
        catch (Exception e)
        {
            Fail(nameof(SetConsent), e);
        }
#else
        NotAvailable(nameof(SetConsent));
#endif
    }

    /// <summary>
    /// Whether the user has granted the "Usage access" special permission
    /// (PACKAGE_USAGE_STATS). Without it the SDK collects nothing.
    /// </summary>
    public static bool IsPermissionGranted()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var context = GetContext())
            {
                if (context == null) return false;
                return Bridge.CallStatic<bool>("isPermissionGranted", context);
            }
        }
        catch (Exception e)
        {
            Fail(nameof(IsPermissionGranted), e);
            return false;
        }
#else
        NotAvailable(nameof(IsPermissionGranted));
        return false;
#endif
    }

    /// <summary>
    /// Opens the system "Usage access" settings screen so the user can grant the permission.
    /// The app is sent to the background; when it regains focus, call
    /// <see cref="RecordPermissionUpdate"/>.
    /// </summary>
    /// <returns>
    /// true if the Usage access screen was opened; false if the device does not have that
    /// screen (the general Settings screen is opened instead) or nothing could be opened.
    /// </returns>
    public static bool OpenUsageAccessSettings()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var context = GetContext())
            {
                if (context == null) return false;
                return Bridge.CallStatic<bool>("openUsageAccessSettings", context);
            }
        }
        catch (Exception e)
        {
            Fail(nameof(OpenUsageAccessSettings), e);
            return false;
        }
#else
        NotAvailable(nameof(OpenUsageAccessSettings));
        return false;
#endif
    }

    /// <summary>
    /// Tells the SDK to re-check and report the current permission state.
    /// Call it when the app returns from the Usage access settings screen
    /// (for example from OnApplicationFocus(true)).
    /// </summary>
    public static void RecordPermissionUpdate()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var context = GetContext())
            {
                if (context == null) return;
                Bridge.CallStatic("recordPermissionUpdate", context);
            }
        }
        catch (Exception e)
        {
            Fail(nameof(RecordPermissionUpdate), e);
        }
#else
        NotAvailable(nameof(RecordPermissionUpdate));
#endif
    }

    /// <summary>
    /// Current SDK state as a JSON string, e.g.
    /// <c>{"initCompleted":true,"jobScheduled":true,"permissionAcquired":false,"version":"1.0.10","consent":false}</c>.
    /// Returns "{}" when the SDK is not available.
    /// </summary>
    public static string GetStateJson()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var context = GetContext())
            {
                if (context == null) return "{}";
                return Bridge.CallStatic<string>("getStateJson", context) ?? "{}";
            }
        }
        catch (Exception e)
        {
            Fail(nameof(GetStateJson), e);
            return "{}";
        }
#else
        NotAvailable(nameof(GetStateJson));
        return "{}";
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaClass s_bridge;

    private static AndroidJavaClass Bridge
    {
        get
        {
            if (s_bridge == null)
            {
                s_bridge = new AndroidJavaClass(BridgeClass);
            }
            return s_bridge;
        }
    }

    /// <summary>
    /// Returns the current Activity (or, on newer Unity versions, the current Context).
    /// The caller disposes it. The bridge immediately switches to the application context,
    /// so no Activity reference is retained on the Java side.
    /// </summary>
    private static AndroidJavaObject GetContext()
    {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            AndroidJavaObject context = null;
            try
            {
                context = player.GetStatic<AndroidJavaObject>("currentContext");
            }
            catch (Exception)
            {
                // Field exists only on newer Unity versions; fall back below.
            }
            if (context == null)
            {
                context = player.GetStatic<AndroidJavaObject>("currentActivity");
            }
            if (context == null)
            {
                Debug.LogWarning(Tag + "No current Android context available.");
            }
            return context;
        }
    }

    private static void Fail(string method, Exception e)
    {
        // Typical causes: the Gradle dependencies were not added (NoClassDefFoundError for
        // com.appinsights.PanelSDK), or Minify stripped the bridge (missing proguard rules).
        Debug.LogWarning(Tag + method + "() failed: " + e.Message);
    }
#else
    private static void NotAvailable(string method)
    {
        Debug.Log(Tag + method + "() ignored: the AppInsights SDK is available on Android devices only.");
    }
#endif
}
