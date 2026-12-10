using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Demo screen for the AppInsights SDK. It is intentionally plain (legacy IMGUI, no prefabs)
/// so the integration steps are easy to read:
///
///   1. Init once per launch with the partner config file and the current consent.
///   2. Let the user grant "Usage access" in system Settings.
///   3. After the app regains focus, tell the SDK to re-check the permission.
///   4. Report consent changes with SetConsent.
///   5. Poll GetStateJson to see what the SDK thinks.
///
/// Collection and upload run in the background via WorkManager; nothing else is needed.
/// </summary>
public class AppInsightsSample : MonoBehaviour
{
    // The partner config file Apptopia issued for this app's package name, copied to
    // Assets/StreamingAssets/panel_config.bin. It is a credential: do not commit it to a public repo.
    private const string ConfigFile = AppInsights.DefaultConfigFile;

    // The consent decision must survive relaunches: a repeat Init() refreshes the SDK's consent
    // flag, so passing a stale `false` would withdraw consent on every start.
    private const string ConsentPrefKey = "appinsights_consent";

    private bool _consent;              // what the user has agreed to in this demo
    private bool _initialized;
    private string _configError;        // null once the SDK accepted the config file
    private string _stateJson = "{}";
    private readonly List<string> _log = new List<string>();
    private Vector2 _logScroll;

    private void Awake()
    {
        // Step 1: initialize on every launch with the stored consent decision.
        _consent = PlayerPrefs.GetInt(ConsentPrefKey, 0) == 1;
        Initialize();
    }

    private void Start()
    {
        // SDK calls are asynchronous (queued on the SDK's own thread), so a state read right after a
        // call is usually stale. Poll periodically so the "State" box catches up on its own.
        InvokeRepeating(nameof(RefreshState), 1f, 2f);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // Step 3: the user may have just come back from the "Usage access" settings screen.
        if (hasFocus && _initialized)
        {
            AppInsights.RecordPermissionUpdate();
            RefreshState();
        }
    }

    private void Initialize()
    {
        _configError = AppInsights.Init(_consent, ConfigFile);
        // A rejected file still leaves the SDK on the file a previous launch accepted, if any, so the
        // other calls stay safe either way.
        _initialized = true;
        Log("Init(consent=" + _consent + ") = " + (_configError ?? "OK"));
        RefreshState();
    }

    private void RefreshState()
    {
        _stateJson = AppInsights.GetStateJson()
                     + "\nconfigValid=" + AppInsights.IsConfigValid()
                     + "  configError=" + (AppInsights.GetConfigError() ?? "none");
    }

    private void Log(string message)
    {
        _log.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "  " + message);
        if (_log.Count > 50) _log.RemoveAt(_log.Count - 1);
        Debug.Log("[AppInsightsSample] " + message);
    }

    // ---------------------------------------------------------------- UI

    private void OnGUI()
    {
        // Scale legacy GUI for phone screens.
        float scale = Mathf.Max(1f, Screen.dpi > 0 ? Screen.dpi / 160f : 2f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale - 40f;

        GUILayout.BeginArea(new Rect(20f, 20f, width, Screen.height / scale - 40f));

        GUILayout.Label("<b>AppInsights SDK — Unity sample</b>", RichLabel());
        GUILayout.Label(Application.platform == RuntimePlatform.Android
            ? "Running on Android."
            : "Not running on Android: every SDK call below is a logged no-op.");
        GUILayout.Space(8f);

        // Step 4: consent.
        bool newConsent = GUILayout.Toggle(_consent, " User consent for data collection");
        if (newConsent != _consent)
        {
            _consent = newConsent;
            PlayerPrefs.SetInt(ConsentPrefKey, _consent ? 1 : 0);
            PlayerPrefs.Save();
            AppInsights.SetConsent(_consent);
            Log("SetConsent(" + _consent + ")");
            RefreshState();
        }

        if (_configError != null)
        {
            GUILayout.Label("<color=red><b>Config file rejected:</b> " + _configError + "</color>", RichLabel());
        }

        if (GUILayout.Button("Init again (same config file)", Button()))
        {
            Initialize();
        }

        // Step 2: usage access permission.
        if (GUILayout.Button("Is usage access granted?", Button()))
        {
            Log("IsPermissionGranted() = " + AppInsights.IsPermissionGranted());
        }
        if (GUILayout.Button("Open Usage Access settings", Button()))
        {
            bool opened = AppInsights.OpenUsageAccessSettings();
            Log("OpenUsageAccessSettings() = " + opened);
        }
        if (GUILayout.Button("Record permission update", Button()))
        {
            AppInsights.RecordPermissionUpdate();
            Log("RecordPermissionUpdate()");
            RefreshState();
        }

        // Step 5: state.
        if (GUILayout.Button("Get state", Button()))
        {
            RefreshState();
            Log("GetStateJson() = " + _stateJson);
        }

        GUILayout.Space(8f);
        GUILayout.Label("<b>State</b> (refreshes every 2 s; SDK calls are asynchronous)", RichLabel());
        GUILayout.Label(_stateJson, WrappedBox(), GUILayout.ExpandWidth(true));

        GUILayout.Space(8f);
        GUILayout.Label("<b>Log</b>", RichLabel());
        _logScroll = GUILayout.BeginScrollView(_logScroll, GUI.skin.box);
        foreach (string line in _log)
        {
            GUILayout.Label(line);
        }
        GUILayout.EndScrollView();

        GUILayout.EndArea();
    }

    private static GUIStyle s_richLabel;
    private static GUIStyle s_wrappedBox;

    private static GUIStyle WrappedBox()
    {
        if (s_wrappedBox == null)
        {
            s_wrappedBox = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.UpperLeft };
        }
        return s_wrappedBox;
    }

    private static GUIStyle RichLabel()
    {
        // GUI.skin is only valid inside OnGUI, so the style is created lazily on first use.
        if (s_richLabel == null)
        {
            s_richLabel = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
        }
        return s_richLabel;
    }

    private static GUILayoutOption Button()
    {
        return GUILayout.Height(36f);
    }
}
