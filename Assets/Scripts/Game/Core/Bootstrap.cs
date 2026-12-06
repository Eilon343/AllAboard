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
        Services.Config = new ScriptableObjectConfigService(economyConfig, combatConfig);
        Services.Auth = new UgsAuthService();
        await Services.Auth.StartAsync();

        Services.Save = new CloudSaveService(Services.Auth,
            new[] { CoinCounter.Key, UpgradeButton.LevelKey });   // the keys that sync
        await Services.Save.LoadAsync();                          // cloud or local, before anyone reads the save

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
    }
}