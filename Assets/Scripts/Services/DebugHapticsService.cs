using UnityEngine;

/// <summary>
/// Used in the Editor, which cannot vibrate: writes to the Console instead.
/// Respects the Vibration setting, so the toggle can be checked without a phone.
/// </summary>
public sealed class DebugHapticsService : IHapticsService
{
    private readonly ISettingsService _settings;
    private readonly HapticGate _gate = new HapticGate();

    // The Editor has no motor, so there is nothing to limit.
    public bool HasStrengthControl => true;

    public DebugHapticsService(ISettingsService settings)
    {
        _settings = settings;
    }

    public void Play(HapticType type)
    {
        // The same rule as on the phone, so the Console shows what the player would really feel.
        if (!_settings.VibrationOn || !_gate.TryEnter(type, Time.realtimeSinceStartup))
            return;

        Debug.Log($"Haptics (local): {type}");
    }
}
