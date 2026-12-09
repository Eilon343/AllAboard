#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

// Turns off Android Auto Backup (android:allowBackup="false") in every Android build.
// With backup on, a reinstall restores old PlayerPrefs, including an old UGS session, so the "clean"
// install starts as an old guest with progress. Progress lives in Cloud Save, so no device backup is needed.
// See DECISIONS.md (2026-12-09, Android Auto Backup off).
public class DisableAndroidBackup : IPostGenerateGradleAndroidProject
{
    const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

    public int callbackOrder => 0;

    // path is the unityLibrary module; its manifest is merged into the app manifest.
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        var manifest = new XmlDocument();
        manifest.Load(manifestPath);

        var application = manifest.SelectSingleNode("/manifest/application") as XmlElement;
        if (application == null)
        {
            Debug.LogError("DisableAndroidBackup: <application> not found in " + manifestPath);
            return;
        }

        application.SetAttribute("allowBackup", AndroidNamespace, "false");
        manifest.Save(manifestPath);
        Debug.Log("DisableAndroidBackup: android:allowBackup=\"false\"");
    }
}
#endif
