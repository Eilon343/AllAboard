using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Decides which music fits the moment: the menu, sailing, a fight or a lost run.
/// Added by Bootstrap. It only reads the run and the combat, so their code does not know about music.
/// </summary>
public sealed class MusicDirector : MonoBehaviour
{
    #region Private Fields

    private MusicConfig _config;

    // Found again in every scene. Both are null outside Level.
    private RunManager _run;
    private CombatEncounter _combat;

    private bool _isHome;
    private bool _lost;
    private float _battleUntil;   // unscaled time until which the battle music stays

    #endregion

    #region Setup

    /// <summary>
    /// Called once by Bootstrap, right after AddComponent.
    /// </summary>
    public void Initialize(MusicConfig config)
    {
        _config = config;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>
    /// A new scene is a clean start: find the run and forget the last one.
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _isHome = scene.name == "Home";
        _run = FindAnyObjectByType<RunManager>();
        _combat = FindAnyObjectByType<CombatEncounter>();
        _lost = false;
        _battleUntil = 0f;

        // The old CombatEncounter was destroyed with its scene, so there is nothing to unsubscribe from.
        if (_combat != null)
            _combat.Ended += OnFightEnded;
    }

    private void OnFightEnded(bool won)
    {
        if (!won)
            _lost = true;
    }

    #endregion

    #region Choosing The Music

    // Play ignores a track that already plays, so asking every frame is cheap.
    private void Update()
    {
        Services.Music?.Play(ChooseTrack());
    }

    private MusicTrack ChooseTrack()
    {
        if (_isHome)
            return MusicTrack.Menu;

        if (_run == null || _combat == null)
            return MusicTrack.None;   // Bootstrap, or a test scene

        if (_lost)
            return MusicTrack.Defeat;

        if (_combat.CurrentState == CombatEncounter.State.Fighting)
            _battleUntil = Time.unscaledTime + _config.calmSeconds;

        return Time.unscaledTime < _battleUntil ? MusicTrack.Battle : MusicTrack.Sailing;
    }

    #endregion
}
