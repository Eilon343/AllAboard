using UnityEngine;

/// <summary>
/// Freezes the level and shows the pause panel.
/// Sits on an active object, because the panel itself starts hidden.
/// </summary>
public sealed class PauseScreenUI : MonoBehaviour
{
    #region Inspector References

    [SerializeField] private GameObject _panel;
    [SerializeField] private CombatEncounter _combat;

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
    /// Stops game time and shows the panel, unless the run already ended.
    /// </summary>
    public void Pause()
    {
        if (_combat.IsRunOver)
            return;

        Time.timeScale = 0f;
        _panel.SetActive(true);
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
}