// Assets/Editor/EconomyDebug.cs: runs only in the editor, never in the game
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > All Aboard > Economy Debug: one Play on the isolated test profile, with F12 = +1000 coins.
static class EconomyDebug
{
    const string MenuPath = "Tools/All Aboard/Economy Debug: Play on Test Profile (F12 = +1000 coins)";

    [MenuItem(MenuPath)]
    static void Play()
    {
        if (EditorSceneManager.playModeStartScene == null)
        {
            Debug.LogWarning("Economy Debug: turn on Tools > Play From Bootstrap first. Bootstrap sets up the test profile.");
            return;
        }
        // Bootstrap reads both and clears them, so the next normal Play is your own profile again.
        SessionState.SetBool(Bootstrap.EditorTestProfileKey, true);
        SessionState.SetBool(Bootstrap.EditorEconomyDebugKey, true);
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(MenuPath, true)]
    static bool PlayValidate() =>
        !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorUtility.scriptCompilationFailed;
}
