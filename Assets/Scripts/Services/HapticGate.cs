/// <summary>
/// Android has one motor, and a new vibration cuts off the one that is playing.
/// The gate keeps a small moment (a wheel notch) from cutting off a big one (a sinking ship).
/// </summary>
public sealed class HapticGate
{
    #region Private Fields

    private int _playingImportance;
    private float _playingUntil;

    #endregion

    #region Gate

    /// <summary>
    /// True when this moment may play now. Equal or higher importance always wins.
    /// </summary>
    public bool TryEnter(HapticType type, float now)
    {
        int importance = Importance(type);

        if (now < _playingUntil && importance < _playingImportance)
            return false;

        _playingImportance = importance;
        _playingUntil = now + Seconds(HapticPattern.For(type));
        return true;
    }

    private static int Importance(HapticType type)
    {
        switch (type)
        {
            case HapticType.PlayerSunk: return 4;
            case HapticType.EnemySunk: return 3;
            case HapticType.PlayerHit: return 2;
            case HapticType.EnemyHit: return 1;
            default: return 0;   // steering
        }
    }

    private static float Seconds(HapticPattern pattern)
    {
        long milliseconds = 0;

        foreach (long step in pattern.Timings)
            milliseconds += step;

        return milliseconds / 1000f;
    }

    #endregion
}
