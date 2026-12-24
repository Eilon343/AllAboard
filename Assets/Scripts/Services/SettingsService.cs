using UnityEngine;

public sealed class SettingsService : ISettingsService
{
    private const string SoundKey = "settings.soundOn";
    private const string VibrationKey = "settings.vibrationOn";

    private readonly ISaveService _save;
    private bool _soundOn;
    private bool _vibrationOn;

    public SettingsService(ISaveService save)
    {
        _save = save;   // hold ref to our save settings mechanism

        // 1 = sound enabled (default).
        _soundOn = _save.GetInt(SoundKey, 1) == 1;

        // 1 = vibration enabled (default).
        _vibrationOn = _save.GetInt(VibrationKey, 1) == 1;

        ApplySound();
    }

    public bool SoundOn
    {
        get => _soundOn;    // let screens read&change the definition

        set
        {
            if (_soundOn == value)
                return;

            _soundOn = value;

            _save.SetInt(SoundKey, value ? 1 : 0);

            ApplySound();
        }
    }

    // Read by the haptics service before every vibration.
    public bool VibrationOn
    {
        get => _vibrationOn;

        set
        {
            if (_vibrationOn == value)
                return;

            _vibrationOn = value;

            _save.SetInt(VibrationKey, value ? 1 : 0);
        }
    }

    private void ApplySound()
    {
        AudioListener.volume = _soundOn ? 1f : 0f;
    }
}