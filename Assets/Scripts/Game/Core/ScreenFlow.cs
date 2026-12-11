using UnityEngine;
using UnityEngine.SceneManagement;

public class ScreenFlow : MonoBehaviour
{
    public void Play()
    {
        SceneManager.LoadScene("Level");
    }
    public void Home()
    {
        _ = Bootstrap.SyncAsync();   // push, or reconnect and sync if the game started offline
        SceneManager.LoadScene("Home");
    }
}

