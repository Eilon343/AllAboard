using UnityEngine;
using UnityEngine.SceneManagement;

// The only script in the Bootstrap scene, the first scene in the Scene List.
public class Bootstrap : MonoBehaviour
{
    // Editor only: the scene you were editing when you pressed Play (set by Assets/Editor/PlayFromBootstrap.cs).
    public const string EditorStartSceneKey = "AllAboard.PlayFromBootstrap.StartScene";
    [SerializeField] EconomyConfig economyConfig;
    [SerializeField] CombatConfig combatConfig;
    [SerializeField] FriendlyConfig friendlyConfig;

    // Android runs at 30 fps unless told otherwise. See DECISIONS.md (2026-12-01).
    const int TargetFrameRate = 60;

    void Awake()
    {
        DontDestroyOnLoad(gameObject); // Services survives every scene change
        Application.targetFrameRate = TargetFrameRate;

        // Start every service here, in order
        Services.Save = new PlayerPrefsSaveService(); // 1 · save
        Services.Config = new ScriptableObjectConfigService(economyConfig, combatConfig, friendlyConfig);// init config using scriptable object
        Services.Settings = new SettingsService(Services.Save); // init settings using save service
        if (economyConfig == null)
            Debug.LogError("Bootstrap: drag the EconomyConfig asset into the Economy Config field");
        if (combatConfig == null)
            Debug.LogError("Bootstrap: drag the CombatConfig asset into the Combat Config field");
        if (friendlyConfig == null)
            Debug.LogError("Bootstrap: drag the FriendlyConfig asset into the Friendly Config field");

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
}