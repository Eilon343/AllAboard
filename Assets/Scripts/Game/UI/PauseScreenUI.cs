using UnityEngine;

/// <summary>
/// Freezes the level and shows the pause screen, with settings and a question before quitting.
/// Sits on an active object, because the screen itself starts hidden.
/// </summary>
public sealed class PauseScreenUI : MonoBehaviour
{
    #region Inspector References

    [Header("Screens")]
    // The whole pause screen: dark background, menu, settings and quit question.
    [SerializeField] private GameObject _panel;
    [SerializeField] private GameObject _menu;
    [SerializeField] private GameObject _settings;
    [SerializeField] private GameObject _quitQuestion;

    [Header("Level")]
    [SerializeField] private RunManager _run;
    [SerializeField] private ScreenFlow _screenFlow;

    #endregion

    #region Private Fields

    // Game speed before the pause. It is 0 while the player chooses a booster.
    private float _timeScaleBeforePause = 1f;

    #endregion

    #region Unity Lifecycle

    /// <summary>
    /// Called by Unity when the app leaves the screen (true) or returns (false).
    /// Pausing on the way out means the panel is already there on return.
    /// </summary>
    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
            Pause();
    }

    // timeScale is shared by the whole game, so every exit from Level must reset it.
    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    #endregion

    #region Pause Control

    /// <summary>
    /// Called by the Menu button in the HUD.
    /// After the run ended there is nothing to pause or lose, so it goes straight Home.
    /// </summary>
    public void OpenMenu()
    {
        if (_run.IsRunOver)
        {
            _screenFlow.Home();
            return;
        }

        Pause();
    }

    /// <summary>
    /// Stops game time and shows the menu, unless the run already ended.
    /// </summary>
    public void Pause()
    {
        if (_run.IsRunOver)
            return;

        // Already paused (the app can leave the screen from the menu): keep the speed we remembered.
        if (!_panel.activeSelf)
            _timeScaleBeforePause = Time.timeScale;

        Time.timeScale = 0f;
        _panel.SetActive(true);
        ShowOnly(_menu);   // always start from the menu
    }

    /// <summary>
    /// Hides the panel and returns to the speed from before the pause. Called by the Resume button.
    /// If the player was choosing a booster, the game stays frozen behind the cards.
    /// </summary>
    public void Resume()
    {
        _panel.SetActive(false);
        Time.timeScale = _timeScaleBeforePause;
    }

    #endregion

    #region Screens Inside The Panel

    /// <summary>
    /// Opens the sound and vibration settings. Called by the Settings button.
    /// </summary>
    public void OpenSettings()
    {
        ShowOnly(_settings);
    }

    /// <summary>
    /// Returns from the settings to the menu. Called by the Back button.
    /// The toggles save every change by themselves.
    /// </summary>
    public void CloseSettings()
    {
        ShowOnly(_menu);
    }

    /// <summary>
    /// Replaces the menu with "are you sure?". Called by the Quit button.
    /// </summary>
    public void AskQuit()
    {
        ShowOnly(_quitQuestion);
    }

    /// <summary>
    /// Returns from the question to the menu. Called by the No button.
    /// The Yes button calls ScreenFlow.Home.
    /// </summary>
    public void CancelQuit()
    {
        ShowOnly(_menu);
    }

    /// <summary>
    /// Shows one of the three screens and hides the other two.
    /// </summary>
    private void ShowOnly(GameObject screen)
    {
        _menu.SetActive(screen == _menu);
        _settings.SetActive(screen == _settings);
        _quitQuestion.SetActive(screen == _quitQuestion);
    }

    #endregion
}
