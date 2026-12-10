package appinsights.unity;

import android.content.Context;
import android.content.Intent;
import android.provider.Settings;
import android.util.Log;

import com.appinsights.PanelSDK;

import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;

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

    /**
     * Initializes the SDK with the partner config file Apptopia issued for this app, read from the
     * APK's assets. Unity copies everything under Assets/StreamingAssets into the APK's assets
     * folder, so a file at Assets/StreamingAssets/panel_config.bin is opened here as
     * "panel_config.bin". Call once per process start, as early as possible.
     *
     * The SDK verifies the file synchronously and throws IllegalArgumentException when it rejects
     * it (application id not listed, file altered or truncated, file needs a newer SDK). That
     * exception is caught here and its reason returned, so C# gets a value instead of an
     * AndroidJavaException.
     *
     * @return null when the SDK accepted the file, otherwise the rejection reason.
     */
    public static String init(Context context, String configAssetName, boolean consent) {
        Context app = context.getApplicationContext();
        InputStream config;
        try {
            config = app.getAssets().open(configAssetName);
        } catch (IOException e) {
            String reason = "config asset '" + configAssetName + "' not found in the APK: " + e;
            Log.e(TAG, "init: " + reason);
            return reason;
        }
        return initWith(app, config, consent);
    }

    /**
     * Same as {@link #init(Context, String, boolean)} with the file's bytes passed in directly, for
     * hosts that bundle it some other way (a TextAsset with the .bytes extension, an asset bundle,
     * a build that splits StreamingAssets into an OBB).
     */
    public static String initWithBytes(Context context, byte[] config, boolean consent) {
        if (config == null) {
            Log.e(TAG, "init: config bytes are null");
            return "config bytes are null";
        }
        return initWith(context.getApplicationContext(), new ByteArrayInputStream(config), consent);
    }

    private static String initWith(Context app, InputStream config, boolean consent) {
        try {
            // The SDK reads the stream to the end and closes it.
            PanelSDK.INSTANCE.init(app, config, consent);
            return null;
        } catch (IllegalArgumentException e) {
            // Already logged by the SDK (tag PanelSDK); the reason is also in getConfigError().
            return e.getMessage() != null ? e.getMessage() : e.toString();
        }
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
     * Why the last init() rejected its config file, or null. Not part of getStateJson(): the SDK keeps
     * it out of the state it serializes.
     */
    public static String getConfigError(Context context) {
        return PanelSDK.INSTANCE.getState(context.getApplicationContext()).getConfigError();
    }

    /**
     * True once this process has loaded a verified config file (from init() or from the copy a
     * previous launch stored). Stays true when a later init() rejects a new file: the SDK keeps
     * running on the file it last accepted.
     */
    public static boolean isConfigValid(Context context) {
        return PanelSDK.INSTANCE.getState(context.getApplicationContext()).getConfigValid();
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
