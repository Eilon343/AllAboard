using UnityEngine;
using UnityEngine.SceneManagement;

public class ScreenFlow : MonoBehaviour
{
    bool _leaving;   // a second tap before the scene changes must not send the event again
    public const string LevelsFinishedKey = "levels.finished";   // the reminder question waits for the first one

    public void Play()
    {
        if (_leaving) return;
        _leaving = true;
        Services.Analytics?.LevelStarted(
            Services.Save.GetInt(UpgradeButton.LevelKey),
            Services.Save.GetInt(CoinCounter.Key));
        SceneManager.LoadScene("Level");
    }
    public void Home()
    {
        if (_leaving) return;
        _leaving = true;
        // Leaving before a result is a quit; after it, the run ended normally.
        var combat = FindAnyObjectByType<CombatEncounter>();
        if (combat != null)
        {
            if (combat.IsRunOver)
                Services.Save.SetInt(LevelsFinishedKey, Services.Save.GetInt(LevelsFinishedKey) + 1);
            else
                Services.Analytics?.LevelQuit((int)Time.timeSinceLevelLoad, combat.HasStarted);
        }

        _ = Bootstrap.SyncAsync();   // push, or reconnect and sync if the game started offline
        SceneManager.LoadScene("Home");
    }
}

