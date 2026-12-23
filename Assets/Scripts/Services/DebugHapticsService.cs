using UnityEngine;

/// <summary>
/// Used in the Editor, which cannot vibrate: writes to the Console instead.
/// Respects the Vibration setting, so the toggle can be checked without a phone.
/// </summary>
public sealed class DebugHapticsService : IHapticsService
{
    private readonly ISettingsService _settings;

    public DebugHapticsService(ISettingsService settings)
    {
        _settings = settings;
    }

    public void Play(HapticType type)
    {
        if (!_settings.VibrationOn)
            return;

        Debug.Log($"Haptics (local): {type}");
    }
}
