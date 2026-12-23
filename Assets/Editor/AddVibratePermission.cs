#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// Adds android.permission.VIBRATE to every Android build.
/// Unity adds it only for Handheld.Vibrate; our native call is invisible to Unity.
/// Same approach as DisableAndroidBackup, so Player Settings stay unchanged.
/// </summary>
public sealed class AddVibratePermission : IPostGenerateGradleAndroidProject
{
    private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
    private const string Permission = "android.permission.VIBRATE";

    // Runs after DisableAndroidBackup (0), which edits the same file.
    public int callbackOrder => 1;

    /// <summary>
    /// Called by Unity after it creates the Gradle project.
    /// path is the unityLibrary module; its manifest is merged into the app manifest.
    /// </summary>
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        var manifest = new XmlDocument();
        manifest.Load(manifestPath);

        // Already there: nothing to add.
        foreach (XmlElement existing in manifest.SelectNodes("/manifest/uses-permission"))
        {
            if (existing.GetAttribute("name", AndroidNamespace) == Permission)
                return;
        }

        XmlElement permission = manifest.CreateElement("uses-permission");
        permission.SetAttribute("name", AndroidNamespace, Permission);
        manifest.DocumentElement.AppendChild(permission);
        manifest.Save(manifestPath);

        Debug.Log("AddVibratePermission: " + Permission);
    }
}
#endif
