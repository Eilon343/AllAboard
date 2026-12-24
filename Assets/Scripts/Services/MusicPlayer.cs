using UnityEngine;

/// <summary>
/// Plays the music with two audio sources: the new song fades in on one while the old song fades out
/// on the other. Lives on the Bootstrap object, so the music continues when the scene changes.
/// The Sound setting mutes AudioListener, so there is nothing to check here.
/// </summary>
public sealed class MusicPlayer : MonoBehaviour, IMusicService
{
    #region Private Fields

    private MusicConfig _config;
    private AudioSource _current;    // fading in, or playing
    private AudioSource _previous;   // fading out, or stopped
    private MusicTrack _track = MusicTrack.None;

    #endregion

    #region Setup

    /// <summary>
    /// Called once by Bootstrap, right after AddComponent.
    /// </summary>
    public void Initialize(MusicConfig config)
    {
        _config = config;
        _current = CreateSource();
        _previous = CreateSource();
    }

    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.volume = 0f;
        source.spatialBlend = 0f;   // 2D: the same volume everywhere
        return source;
    }

    #endregion

    #region Music

    public void Play(MusicTrack track)
    {
        if (track == _track)
            return;

        _track = track;

        // Swap roles: the song that plays now starts to fade out from the volume it reached.
        (_current, _previous) = (_previous, _current);

        _current.Stop();
        _current.volume = 0f;
        _current.clip = _config.PickSong(track);

        if (_current.clip != null)
            _current.Play();
    }

    /// <summary>
    /// Moves both volumes a little every frame. Unscaled time: the fade must also run while the game is paused.
    /// </summary>
    private void Update()
    {
        if (_config == null)
            return;

        float step = _config.volume / _config.fadeSeconds * Time.unscaledDeltaTime;

        _current.volume = Mathf.MoveTowards(_current.volume, _config.volume, step);
        _previous.volume = Mathf.MoveTowards(_previous.volume, 0f, step);

        if (_previous.isPlaying && _previous.volume <= 0f)
            _previous.Stop();   // a silent stream still costs CPU
    }

    #endregion
}
