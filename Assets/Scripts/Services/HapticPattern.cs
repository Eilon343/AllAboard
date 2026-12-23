/// <summary>
/// One vibration: a list of steps, each with a length and a strength.
/// The timings started in the Mechanics Lab (haptics.js) and are tuned on a real phone.
/// </summary>
public sealed class HapticPattern
{
    #region Data

    // Length of each step, in milliseconds.
    public readonly long[] Timings;

    // Strength of each step: 0 = silent gap, 255 = strongest.
    public readonly int[] Amplitudes;

    private HapticPattern(long[] timings, int[] amplitudes)
    {
        Timings = timings;
        Amplitudes = amplitudes;
    }

    #endregion

    #region Patterns

    // Short and light: it happens many times in one fight.
    private static readonly HapticPattern PlayerHit = new HapticPattern(
        new long[] { 60 },
        new[] { 140 });

    // Two rising beats: a reward.
    private static readonly HapticPattern EnemySunk = new HapticPattern(
        new long[] { 60, 50, 140 },
        new[] { 130, 0, 220 });

    // One long, strong rumble that fades out: a loss.
    private static readonly HapticPattern PlayerSunk = new HapticPattern(
        new long[] { 250, 150, 150 },
        new[] { 255, 150, 70 });

    /// <summary>
    /// Returns the pattern that belongs to a game moment.
    /// </summary>
    public static HapticPattern For(HapticType type)
    {
        switch (type)
        {
            case HapticType.EnemySunk: return EnemySunk;
            case HapticType.PlayerSunk: return PlayerSunk;
            default: return PlayerHit;
        }
    }

    #endregion
}
