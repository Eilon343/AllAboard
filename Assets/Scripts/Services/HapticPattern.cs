using System.Collections.Generic;
using UnityEngine;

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

    // Lighter than PlayerHit, so the hand can tell who was hit.
    private static readonly HapticPattern EnemyHit = new HapticPattern(
        new long[] { 25 },
        new[] { 90 });

    // One notch of the wheel. Barely there, because it repeats all the time.
    private static readonly HapticPattern SteeringTick = new HapticPattern(
        new long[] { 15 },
        new[] { 60 });

    // The wheel cannot turn any further.
    private static readonly HapticPattern SteeringLimit = new HapticPattern(
        new long[] { 40 },
        new[] { 130 });

    /// <summary>
    /// Returns the pattern that belongs to a game moment.
    /// </summary>
    public static HapticPattern For(HapticType type)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // A pattern that is being tuned in the Haptics Lab replaces the built-in one.
        if (Tuned.TryGetValue(type, out HapticPattern tuned))
            return tuned;
#endif

        switch (type)
        {
            case HapticType.EnemySunk: return EnemySunk;
            case HapticType.PlayerSunk: return PlayerSunk;
            case HapticType.EnemyHit: return EnemyHit;
            case HapticType.SteeringTick: return SteeringTick;
            case HapticType.SteeringLimit: return SteeringLimit;
            default: return PlayerHit;
        }
    }

    #endregion

    #region Tuning (Editor and development builds only)

#if UNITY_EDITOR || DEVELOPMENT_BUILD

    // Kept in memory only: a restart brings back the built-in patterns.
    private static readonly Dictionary<HapticType, HapticPattern> Tuned =
        new Dictionary<HapticType, HapticPattern>();

    /// <summary>
    /// Replaces the pattern of a game moment with a row of pulses, until the game restarts.
    /// change: 0 = equal pulses, below 0 = each pulse is weaker, above 0 = each pulse is stronger.
    /// It is a percentage: -80 means the last pulse has 20% of the strength.
    /// </summary>
    public static void Tune(HapticType type, int strength, int length, int pulses, int gap, int change)
    {
        // Pulses with a silent step between them: pulse, gap, pulse, gap, pulse.
        var timings = new long[pulses * 2 - 1];
        var amplitudes = new int[pulses * 2 - 1];

        for (int i = 0; i < timings.Length; i++)
        {
            bool isPulse = i % 2 == 0;

            timings[i] = isPulse ? length : gap;
            amplitudes[i] = isPulse ? PulseStrength(i / 2, pulses, strength, change) : 0;
        }

        Tuned[type] = new HapticPattern(timings, amplitudes);
    }

    // Falling: starts at full strength. Rising: ends at full strength.
    private static int PulseStrength(int pulse, int pulses, int strength, int change)
    {
        if (pulses == 1)
            return strength;

        float progress = (float)pulse / (pulses - 1);                  // 0 = first pulse, 1 = last
        float distance = change < 0 ? progress : 1f - progress;        // how far from the strongest pulse
        float factor = 1f - Mathf.Abs(change) / 100f * distance;

        // Never 0: Android reads 0 as a silent gap.
        return Mathf.Max(1, Mathf.RoundToInt(strength * factor));
    }

    /// <summary>
    /// Returns a game moment to its built-in pattern.
    /// </summary>
    public static void ResetTuning(HapticType type)
    {
        Tuned.Remove(type);
    }

#endif

    #endregion
}
