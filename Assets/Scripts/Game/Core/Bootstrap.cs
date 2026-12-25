using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UnityConsent;

// The only script in the Bootstrap scene, the first scene in the Scene List.
public class Bootstrap : MonoBehaviour
{
    // Editor only: the scene you were editing when you pressed Play (set by Assets/Editor/PlayFromBootstrap.cs).
    public const string EditorStartSceneKey = "AllAboard.PlayFromBootstrap.StartScene";
    // Editor only: set for one Play by the Analytics Lab, which must not touch the developer's save or account.
    public const string EditorTestProfileKey = "AllAboard.AnalyticsLab.TestProfile";
    [SerializeField] EconomyConfig economyConfig;
    [SerializeField] CombatConfig combatConfig;
    [SerializeField] RunConfig runConfig;
    [SerializeField] MusicConfig musicConfig;

    // Android runs at 30 fps unless told otherwise. See DECISIONS.md (2026-12-01).
    const int TargetFrameRate = 60;

    // Offline: try to sign in again at most this often, at checkpoints (back to Home, back from the background).
    const float ReconnectIntervalSeconds = 30f;
    static float _nextReconnectTime;

    void Awake()
    {
        DontDestroyOnLoad(gameObject); // Services survives every scene change
        Application.targetFrameRate = TargetFrameRate;
    }

    private async void Start()
    {
        if (economyConfig == null)
            Debug.LogError("Bootstrap: drag the EconomyConfig asset into the Economy Config field");
        if (combatConfig == null)
            Debug.LogError("Bootstrap: drag the CombatConfig asset into the Combat Config field");
        if (runConfig == null)
            Debug.LogError("Bootstrap: drag the RunConfig asset into the Run Config field");
        // Start every service here, in order
        var config = new UgsConfigService(economyConfig, combatConfig, runConfig);   // local defaults until Remote Config answers
        Services.Config = config;

        bool testProfile = false;
#if UNITY_EDITOR
        testProfile = UnityEditor.SessionState.GetBool(EditorTestProfileKey, false);
        if (testProfile)
        {
            UnityEditor.SessionState.EraseBool(EditorTestProfileKey);      // this Play only
            UnityEditor.SessionState.EraseString(EditorStartSceneKey);     // automated runs start at Home
        }
#endif
        Services.Auth = new UgsAuthService(testProfile);
        await Services.Auth.StartAsync();
        StartAnalytics();   // after StartAsync: that is where UGS initializes

        Services.Save = new CloudSaveService(Services.Auth,
            new[] { CoinCounter.Key, UpgradeButton.LevelKey },    // the keys that sync
            testProfile ? UgsAuthService.TestProfile + "." : "");
        await Services.Save.LoadAsync();                          // cloud or local, before anyone reads the save

        await config.FetchAsync(Services.Auth.IsSignedIn);       // Remote Config after sign-in, 3 s max, defaults on failure
        // Only a fresh Remote fetch says which Game Override group this player is in.
        if (config.Source == UgsConfigService.RemoteSource)
            Services.Analytics.ConfigAssigned(config.AssignmentId, config.Economy.coinsPerLevel);

        Services.Settings = new SettingsService(Services.Save);  // now reads the loaded save
        Services.Reminders = Application.platform == RuntimePlatform.Android ? new AndroidReminderService() : new DebugReminderService();
        gameObject.AddComponent<ReminderScheduler>();
        // After Settings: the haptics service checks VibrationOn before every vibration.
        Services.Haptics = Application.platform == RuntimePlatform.Android
            ? new AndroidHapticsService(Services.Settings)
            : new DebugHapticsService(Services.Settings);
        StartMusic();   // after Settings, so a muted game never plays a first note

        StartAds();

        // ADDED HP system:
        int upgradeLevel = Services.Save.GetInt(
            UpgradeButton.LevelKey);

        int maxHp = Services.Config.Economy.MaxHp(upgradeLevel);

        Services.PlayerHealth = new ShipHealth(maxHp);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        gameObject.AddComponent<ShipHealthDebug>();
        gameObject.AddComponent<HapticsLab>();
        gameObject.AddComponent<RunDebug>();
#endif

        Debug.Log("Bootstrap: services ready");

#if UNITY_EDITOR
        // Editor only: go straight to the scene you pressed Play from. On the phone this block doesn't exist.
        var editorScene = UnityEditor.SessionState.GetString(EditorStartSceneKey, "");
        if (!string.IsNullOrEmpty(editorScene))
        {
            UnityEditor.SessionState.EraseString(EditorStartSceneKey);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                editorScene, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif

        SceneManager.LoadScene("Home"); // only now: the first screen
    }

    // The player makes the sound, the director chooses the song. Without a config the game stays silent.
    void StartMusic()
    {
        if (musicConfig == null)
        {
            Debug.LogWarning("Bootstrap: no Music Config. Run Tools > All Aboard > Set Up Music");
            return;
        }

        var player = gameObject.AddComponent<MusicPlayer>();
        player.Initialize(musicConfig);
        Services.Music = player;
        gameObject.AddComponent<MusicDirector>().Initialize(musicConfig);
    }

    // Consent, then the analytics service. Runs at start, and again if the game started offline and UGS came up later.
    static void StartAnalytics()
    {
        // Granted only in the Editor and development builds. A release build collects nothing
        // until a real consent screen asks the player (privacy lesson).
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        const ConsentStatus analyticsConsent = ConsentStatus.Granted;
#else
        const ConsentStatus analyticsConsent = ConsentStatus.Unspecified;
#endif
        try
        {
            EndUserConsent.SetConsentState(new ConsentState { AnalyticsIntent = analyticsConsent });
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Bootstrap: analytics consent not set: {ex.GetType().Name}");   // never stops the game
        }
        Services.Analytics = UgsAnalytics.IsReady ? new UgsAnalytics() : new DebugAnalytics();
    }

    void StartAds()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
    Services.Ads = gameObject.AddComponent<AdMobAdsService>();
#else
        Services.Ads = gameObject.AddComponent<DummyAdsService>();
#endif
        Services.Ads.Initialize();
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause) _ = Services.Save?.PushAsync();
        else _ = SyncAsync();   // back from the background: reconnect if the game started offline
    }

    // Losing focus (notification shade, app switcher) can be the last moment before Android kills us.
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) _ = Services.Save?.PushAsync();
    }

    // A checkpoint: push when signed in; when offline, try to sign in again and sync without a restart.
    public static async Task SyncAsync()
    {
        if (Services.Auth == null || Services.Save == null) return;   // Bootstrap has not finished yet
        if (Services.Auth.IsSignedIn)
        {
            await Services.Save.PushAsync();
            return;
        }

        if (Time.realtimeSinceStartup < _nextReconnectTime) return;
        _nextReconnectTime = Time.realtimeSinceStartup + ReconnectIntervalSeconds;

        // Resumes the cached session, so it is the same player who owns the progress on this device.
        bool signedIn = await Services.Auth.StartAsync();
        if (Services.Analytics is DebugAnalytics) StartAnalytics();   // UGS may be initialized now
        if (!signedIn) return;   // still offline
        await Services.Save.LoadAsync();                  // offline changes are dirty, so the phone wins and they are pushed
        Debug.Log("Bootstrap: back online, progress synced");
    }
}