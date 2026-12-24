/// <summary>
/// Plays the background music. The game says which moment it is, not which file to play.
/// </summary>
public interface IMusicService
{
    /// <summary>
    /// Fades to this track. Asking for the track that already plays does nothing.
    /// </summary>
    void Play(MusicTrack track);
}
