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
    private static readonly string[] Permissions =
    {
    "android.permission.VIBRATE",
    // The reminder needs it after a phone restart. Google's ad SDK removes it from the libraries' manifests.
    "android.permission.RECEIVE_BOOT_COMPLETED",
    };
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

        foreach (string permission in Permissions)
            AddPermission(manifest, permission);

        manifest.Save(manifestPath);
    }

    private static void AddPermission(XmlDocument manifest, string permission)
    {
        // Already there: nothing to add.
        foreach (XmlElement existing in manifest.SelectNodes("/manifest/uses-permission"))
        {
            if (existing.GetAttribute("name", AndroidNamespace) == permission)
                return;
        }

        XmlElement element = manifest.CreateElement("uses-permission");
        element.SetAttribute("name", AndroidNamespace, permission);
        manifest.DocumentElement.AppendChild(element);
        Debug.Log("AddVibratePermission: " + permission);
    }
}
#endif
