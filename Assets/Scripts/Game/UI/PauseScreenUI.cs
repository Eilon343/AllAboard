using UnityEngine;

/// <summary>
/// Freezes the level and shows the pause screen, with a question before quitting.
/// Sits on an active object, because the screen itself starts hidden.
/// </summary>
public sealed class PauseScreenUI : MonoBehaviour
{
    #region Inspector References

    [Header("Screens")]
    // The whole pause screen: dark background, menu and quit question.
    [SerializeField] private GameObject _panel;
    [SerializeField] private GameObject _menu;
    [SerializeField] private GameObject _quitQuestion;

    [Header("Level")]
    [SerializeField] private CombatEncounter _combat;
    [SerializeField] private ScreenFlow _screenFlow;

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
        if (_combat.IsRunOver)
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
        if (_combat.IsRunOver)
            return;

        Time.timeScale = 0f;
        _panel.SetActive(true);
        CancelQuit();   // always start from the menu, not from the question
    }

    /// <summary>
    /// Hides the panel and lets game time run again. Called by the Resume button.
    /// </summary>
    public void Resume()
    {
        _panel.SetActive(false);
        Time.timeScale = 1f;
    }

    #endregion

    #region Quit Question

    /// <summary>
    /// Replaces the menu with "are you sure?". Called by the Quit button.
    /// </summary>
    public void AskQuit()
    {
        _menu.SetActive(false);
        _quitQuestion.SetActive(true);
    }

    /// <summary>
    /// Returns from the question to the menu. Called by the No button.
    /// The Yes button calls ScreenFlow.Home.
    /// </summary>
    public void CancelQuit()
    {
        _quitQuestion.SetActive(false);
        _menu.SetActive(true);
    }

    #endregion
}
