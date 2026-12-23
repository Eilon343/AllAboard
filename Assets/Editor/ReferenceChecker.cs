using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Finds empty and broken references in the open scenes.
/// Read-only: it reports to the Console and never changes the project.
/// Click a line in the Console to select the object.
/// </summary>
public static class ReferenceChecker
{
    #region Settings

    // Only our own scripts are checked. Unity's components have many fields that are empty on purpose.
    private const string ScriptsFolder = "Assets/Scripts/";

    #endregion

    #region Menu

    /// <summary>
    /// Checks every open scene and prints a summary.
    /// </summary>
    [MenuItem("Tools/All Aboard/Check References")]
    private static void CheckOpenScenes()
    {
        int problems = 0;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);

            if (scene.isLoaded)
                problems += CheckScene(scene);
        }

        if (problems == 0)
            Debug.Log("Reference Checker: no problems found.");
        else
            Debug.LogWarning($"Reference Checker: {problems} problem(s) found.");
    }

    #endregion

    #region Checks

    /// <summary>
    /// Checks all objects in one scene, hidden ones included.
    /// </summary>
    private static int CheckScene(Scene scene)
    {
        int problems = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                problems += CheckObject(child.gameObject);
        }

        return problems;
    }

    /// <summary>
    /// Checks the scripts on one object.
    /// </summary>
    private static int CheckObject(GameObject target)
    {
        int problems = 0;

        foreach (MonoBehaviour script in target.GetComponents<MonoBehaviour>())
        {
            // Unity returns null when the script file was deleted or its .meta changed.
            if (script == null)
            {
                Debug.LogError($"Missing script on {PathOf(target)}", target);
                problems++;
                continue;
            }

            if (IsOurScript(script))
                problems += CheckFields(script);
        }

        return problems;
    }

    /// <summary>
    /// Checks every Inspector field of one script that points to another object.
    /// </summary>
    private static int CheckFields(MonoBehaviour script)
    {
        int problems = 0;

        using (var serialized = new SerializedObject(script))
        {
            SerializedProperty field = serialized.GetIterator();

            while (field.NextVisible(true))
            {
                if (field.propertyType != SerializedPropertyType.ObjectReference ||
                    field.objectReferenceValue != null)
                    continue;

                Debug.LogWarning(
                    $"Empty reference: {script.GetType().Name}.{field.propertyPath} on {PathOf(script.gameObject)}",
                    script);
                problems++;
            }
        }

        return problems;
    }

    #endregion

    #region Helpers

    private static bool IsOurScript(MonoBehaviour script)
    {
        string path = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(script));

        return path.StartsWith(ScriptsFolder);
    }

    /// <summary>
    /// Builds the full Hierarchy path, for example Canvas/PopUps/PNL_Pause.
    /// </summary>
    private static string PathOf(GameObject target)
    {
        string path = target.name;

        for (Transform parent = target.transform.parent; parent != null; parent = parent.parent)
            path = parent.name + "/" + path;

        return path;
    }

    #endregion
}
