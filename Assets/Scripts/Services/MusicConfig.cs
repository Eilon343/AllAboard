using UnityEngine;

/// <summary>
/// Which songs belong to each moment, and how the music moves between them.
/// With more than one song in a list, a random one is picked every time.
/// </summary>
[CreateAssetMenu(menuName = "Game/MusicConfig")]
public sealed class MusicConfig : ScriptableObject
{
    #region Songs

    [Header("Songs")]
    public AudioClip[] menu;
    public AudioClip[] sailing;
    public AudioClip[] battle;
    public AudioClip[] defeat;

    #endregion

    #region Feel

    [Header("Feel")]
    [Range(0f, 1f)] public float volume = 0.6f;   // leaves room for the sound effects
    [Min(0.05f)] public float fadeSeconds = 1.2f;
    [Tooltip("How long the battle music stays after a fight, so it does not stop between two ships of one wave.")]
    [Min(0f)] public float calmSeconds = 4f;

    #endregion

    #region Lookup

    /// <summary>
    /// A song for this moment, or null when its list is empty (then there is silence).
    /// </summary>
    public AudioClip PickSong(MusicTrack track)
    {
        AudioClip[] songs = SongsFor(track);

        if (songs == null || songs.Length == 0)
            return null;

        return songs[Random.Range(0, songs.Length)];
    }

    private AudioClip[] SongsFor(MusicTrack track)
    {
        switch (track)
        {
            case MusicTrack.Menu: return menu;
            case MusicTrack.Sailing: return sailing;
            case MusicTrack.Battle: return battle;
            case MusicTrack.Defeat: return defeat;
            default: return null;
        }
    }

    #endregion
}
