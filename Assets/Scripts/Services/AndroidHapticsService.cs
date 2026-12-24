using UnityEngine;

/// <summary>
/// Vibrates the phone through Android's own Vibrator and VibrationEffect classes.
/// Needs the VIBRATE permission (Assets/Editor/AddVibratePermission.cs).
/// </summary>
public sealed class AndroidHapticsService : IHapticsService
{
    #region Constants

    // Android's name for the vibrator system service (Context.VIBRATOR_SERVICE).
    private const string VibratorService = "vibrator";

    // Tells createWaveform to play the pattern once.
    private const int NoRepeat = -1;

    #endregion

    #region Private Fields

    private readonly ISettingsService _settings;
    private readonly HapticGate _gate = new HapticGate();

    // Java objects, created once and reused for every vibration.
    private readonly AndroidJavaObject _vibrator;
    private readonly AndroidJavaClass _effectClass;

    // False on a device without a vibration motor.
    private readonly bool _canVibrate;

    #endregion

    #region Properties

    public bool HasStrengthControl { get; }

    #endregion

    #region Setup

    /// <summary>
    /// Finds the phone's vibrator. If anything fails,
    /// the game continues without vibration.
    /// </summary>
    public AndroidHapticsService(ISettingsService settings)
    {
        _settings = settings;

        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", VibratorService);
            }

            _effectClass = new AndroidJavaClass("android.os.VibrationEffect");
            _canVibrate = _vibrator != null && _vibrator.Call<bool>("hasVibrator");
            HasStrengthControl = _canVibrate && _vibrator.Call<bool>("hasAmplitudeControl");
        }
        catch (AndroidJavaException ex)
        {
            Debug.LogWarning($"Haptics: vibrator not available: {ex.Message}");
        }
    }

    #endregion

    #region Playback

    /// <summary>
    /// Plays the pattern of a game moment, unless the player turned vibration off.
    /// A new vibration replaces one that is still playing, unless that one is more important.
    /// </summary>
    public void Play(HapticType type)
    {
        if (!_canVibrate || !_settings.VibrationOn)
            return;

        // Real time: vibrations also play while the game is paused.
        if (!_gate.TryEnter(type, Time.realtimeSinceStartup))
            return;

        HapticPattern pattern = HapticPattern.For(type);

        try
        {
            // Java: VibrationEffect.createWaveform(long[] timings, int[] amplitudes, int repeat)
            using (var effect = _effectClass.CallStatic<AndroidJavaObject>(
                       "createWaveform", pattern.Timings, pattern.Amplitudes, NoRepeat))
            {
                // Java: vibrator.vibrate(effect)
                _vibrator.Call("vibrate", effect);
            }
        }
        catch (AndroidJavaException ex)
        {
            // For example a SecurityException when the VIBRATE permission is missing.
            Debug.LogWarning($"Haptics: {type} failed: {ex.Message}");
        }
    }

    #endregion
}
