using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One click that connects the music: import settings, the MusicConfig asset, the Bootstrap field,
/// and removing the old music object from Home. Safe to run again: it keeps the volumes you tuned.
/// </summary>
public static class MusicSetup
{
    #region Paths

    private const string MusicFolder = "Assets/Audio/Music/";
    private const string ConfigPath = "Assets/Config/MusicConfig.asset";
    private const string BootstrapScene = "Assets/Scenes/Bootstrap.unity";
    private const string HomeScene = "Assets/Scenes/Home.unity";

    private static readonly string[] Menu = { "Menu/Tides_and_Timber.mp3" };
    private static readonly string[] Sailing = { "FreeRoam/sunlight_over_the_bow.mp3" };
    private static readonly string[] Battle = { "Battle/Salt_Spray_Skirmish.mp3", "Battle/Tides_of_Iron_and_Oak.mp3" };
    private static readonly string[] Defeat = { "Sad/The_Salted_Horizon.mp3" };

    #endregion

    #region Menu Item

    [MenuItem("Tools/All Aboard/Set Up Music")]
    private static void SetUp()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Music Setup: stop Play first.");
            return;
        }

        // Asks about unsaved scenes. Cancel stops here and changes nothing.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!CreateOrUpdateConfig() || !ConnectBootstrap())
            return;

        RemoveOldMusicFromHome();
        Debug.Log("Music Setup: done. Press Play.");
    }

    #endregion

    #region Songs

    private static bool CreateOrUpdateConfig()
    {
        AudioClip[] menu = Load(Menu);
        AudioClip[] sailing = Load(Sailing);
        AudioClip[] battle = Load(Battle);
        AudioClip[] defeat = Load(Defeat);

        if (menu == null || sailing == null || battle == null || defeat == null)
            return false;   // Load already said which file is missing

        var config = AssetDatabase.LoadAssetAtPath<MusicConfig>(ConfigPath);

        if (config == null)
        {
            config = ScriptableObject.CreateInstance<MusicConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
        }

        config.menu = menu;
        config.sailing = sailing;
        config.battle = battle;
        config.defeat = defeat;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        return true;
    }

    /// <summary>
    /// Loads the songs and makes them stream. Returns null if a file is missing.
    /// </summary>
    private static AudioClip[] Load(string[] files)
    {
        var clips = new AudioClip[files.Length];

        for (int i = 0; i < files.Length; i++)
        {
            string path = MusicFolder + files[i];

            if (!File.Exists(path))
            {
                Debug.LogError("Music Setup: missing file " + path);
                return null;
            }

            StreamFromDisk(path);
            clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        return clips;
    }

    /// <summary>
    /// Streaming reads a song in small pieces. Unpacked in memory, one song would take 20-28 MB.
    /// </summary>
    private static void StreamFromDisk(string path)
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;

        if (settings.loadType == AudioClipLoadType.Streaming)
            return;

        settings.loadType = AudioClipLoadType.Streaming;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.5f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    #endregion

    #region Scenes

    private static bool ConnectBootstrap()
    {
        Scene scene = EditorSceneManager.OpenScene(BootstrapScene);

        // Load the config only now: opening a scene unloads assets that no scene uses yet.
        var config = AssetDatabase.LoadAssetAtPath<MusicConfig>(ConfigPath);
        var bootstrap = Object.FindAnyObjectByType<Bootstrap>();
        var serialized = new SerializedObject(bootstrap);
        serialized.FindProperty("musicConfig").objectReferenceValue = config;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // Check the result, so a failed connection never ends with "done".
        serialized.Update();

        if (serialized.FindProperty("musicConfig").objectReferenceValue == null)
        {
            Debug.LogError("Music Setup: Bootstrap is not connected. Drag MusicConfig into its Music Config field.");
            return false;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        return EditorSceneManager.SaveScene(scene);
    }

    /// <summary>
    /// The old AudioManager object plays one song on its own. With it, two songs would play together.
    /// </summary>
    private static void RemoveOldMusicFromHome()
    {
        Scene scene = EditorSceneManager.OpenScene(HomeScene);
        GameObject old = GameObject.Find("AudioManager");

        if (old == null)
            return;

        Object.DestroyImmediate(old);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    #endregion
}
