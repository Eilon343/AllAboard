using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// The only script in the Bootstrap scene, the first scene in the Scene List.
public class Bootstrap : MonoBehaviour
{
    // Editor only: the scene you were editing when you pressed Play (set by Assets/Editor/PlayFromBootstrap.cs).
    public const string EditorStartSceneKey = "AllAboard.PlayFromBootstrap.StartScene";
    [SerializeField] EconomyConfig economyConfig;
    [SerializeField] CombatConfig combatConfig;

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
        // Start every service here, in order
        var config = new UgsConfigService(economyConfig, combatConfig);   // local defaults until Remote Config answers
        Services.Config = config;
        Services.Auth = new UgsAuthService();
        await Services.Auth.StartAsync();

        Services.Save = new CloudSaveService(Services.Auth,
            new[] { CoinCounter.Key, UpgradeButton.LevelKey });   // the keys that sync
        await Services.Save.LoadAsync();                          // cloud or local, before anyone reads the save

        await config.FetchAsync(Services.Auth.IsSignedIn);       // Remote Config after sign-in, 3 s max, defaults on failure

        Services.Settings = new SettingsService(Services.Save);  // now reads the loaded save

        // ADDED HP system:
        int upgradeLevel = Services.Save.GetInt(
            UpgradeButton.LevelKey);

        int maxHp = Services.Config.Economy.MaxHp(upgradeLevel);

        Services.PlayerHealth = new ShipHealth(maxHp);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        gameObject.AddComponent<ShipHealthDebug>();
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
    private void OnApplicationPause(bool pause)
    {
        if (pause) _ = Services.Save?.PushAsync();
        else _ = SyncAsync();   // back from the background: reconnect if the game started offline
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
        if (!await Services.Auth.StartAsync()) return;   // still offline
        await Services.Save.LoadAsync();                  // offline changes are dirty, so the phone wins and they are pushed
        Debug.Log("Bootstrap: back online, progress synced");
    }
}