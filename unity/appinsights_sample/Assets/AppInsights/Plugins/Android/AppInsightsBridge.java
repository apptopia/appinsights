package appinsights.unity;

import android.content.Context;
import android.content.Intent;
import android.provider.Settings;
import android.util.Log;

import com.appinsights.PanelSDK;

/**
 * Static Java entry points for Unity's AndroidJavaClass. Each method takes the Context that
 * Unity passes in (the current Activity), switches to the application context and forwards the
 * call to the PanelSDK singleton. No Activity reference is retained.
 *
 * Unity compiles this file as a Java source plug-in when building for Android.
 */
public final class AppInsightsBridge {
    private static final String TAG = "AppInsightsBridge";

    private AppInsightsBridge() {}

    /** Initializes the SDK. Call once per process start, as early as possible. */
    public static void init(Context context, String partnerId, String partnerKey, boolean consent) {
        PanelSDK.INSTANCE.init(context.getApplicationContext(), partnerId, partnerKey, consent);
    }

    /** Reports a consent change. Requires init() to have been called first. */
    public static void setConsent(boolean consent) {
        PanelSDK.INSTANCE.setConsent(consent);
    }

    /** True when the user has granted "Usage access" (PACKAGE_USAGE_STATS). */
    public static boolean isPermissionGranted(Context context) {
        return PanelSDK.INSTANCE.isPermissionGranted(context.getApplicationContext());
    }

    /** Asks the SDK to re-check and report the permission state (call after returning from Settings). */
    public static void recordPermissionUpdate(Context context) {
        PanelSDK.INSTANCE.recordPermissionUpdate(context.getApplicationContext());
    }

    /** Current SDK state serialized as JSON. */
    public static String getStateJson(Context context) {
        return String.valueOf(PanelSDK.INSTANCE.getState(context.getApplicationContext()).toJson());
    }

    /**
     * Opens the system "Usage access" settings screen. Falls back to the main Settings screen on
     * devices that do not expose the usage-access screen. Never throws: some OEM builds reject
     * the intent with SecurityException or other runtime errors instead of
     * ActivityNotFoundException, so every failure is caught and reported as a boolean.
     *
     * @return true if the usage-access screen was opened.
     */
    public static boolean openUsageAccessSettings(Context context) {
        Context app;
        try {
            app = context.getApplicationContext();
        } catch (Exception e) {
            Log.w(TAG, "No application context available", e);
            return false;
        }
        if (startSettings(app, Settings.ACTION_USAGE_ACCESS_SETTINGS)) {
            return true;
        }
        Log.w(TAG, "Usage access settings screen not available, opening Settings instead");
        startSettings(app, Settings.ACTION_SETTINGS);
        return false;
    }

    private static boolean startSettings(Context app, String action) {
        try {
            Intent intent = new Intent(action);
            intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            app.startActivity(intent);
            return true;
        } catch (Exception e) {
            // ActivityNotFoundException, SecurityException, IllegalStateException and
            // whatever else a customised ROM throws: log and report failure.
            Log.w(TAG, "Could not start " + action, e);
            return false;
        }
    }
}
