using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScreenFlow : MonoBehaviour
{
    [Header("Home only")]
    [SerializeField] private UIFade ui;
    [SerializeField] private ShipBob ship;

    bool _leaving;   // a second tap before the scene changes must not send the event again
    public const string LevelsFinishedKey = "levels.finished";   // the reminder question waits for the first one

    public void Play()
    {
        if (_leaving) return;
        _leaving = true;
        Services.Analytics?.LevelStarted(
            Services.Save.GetInt(UpgradeButton.LevelKey),
            Services.Save.GetInt(CoinCounter.Key));
        StartCoroutine(LoadLevel());
    }

    /// <summary>Loads Level behind the fade. Level opens on the same picture, then zooms out.</summary>
    private IEnumerator LoadLevel()
    {
        AsyncOperation load = SceneManager.LoadSceneAsync("Level");
        load.allowSceneActivation = false;   // wait for the fade
        ship.Settle();
        yield return ui.FadeTo(0f);
        load.allowSceneActivation = true;
    }

    public void Home()
    {
        if (_leaving) return;
        _leaving = true;
        // Leaving before a result is a quit; after it, the run ended normally.
        var run = FindAnyObjectByType<RunManager>();
        if (run != null)
        {
            if (run.IsRunOver)
                Services.Save.SetInt(LevelsFinishedKey, Services.Save.GetInt(LevelsFinishedKey) + 1);
            else
                Services.Analytics?.LevelQuit((int)Time.timeSinceLevelLoad, run.HasStarted);
        }

        _ = Bootstrap.SyncAsync();   // push, or reconnect and sync if the game started offline
        SceneManager.LoadScene("Home");
    }
}

