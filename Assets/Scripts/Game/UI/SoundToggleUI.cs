
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays and controls the shared sound preference.
/// Synchronizes all active sound toggle instances.
/// </summary>
[RequireComponent(typeof(Toggle))]
public sealed class SoundToggleUI : MonoBehaviour
{
    #region Inspector References

    [Header("Visuals")]
    [SerializeField] private Image _icon;
    [SerializeField] private Sprite _soundOnSprite;
    [SerializeField] private Sprite _soundOffSprite;

    #endregion

    #region Private Fields

    private Toggle _toggle;

    // Last sound state displayed by this UI instance.
    private bool? _lastSoundState;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        _toggle = GetComponent<Toggle>();
    }

    private void OnEnable()
    {
        // Force a refresh whenever this panel opens.
        _lastSoundState = null;

        _toggle.onValueChanged.RemoveListener(OnSoundChanged);
        _toggle.onValueChanged.AddListener(OnSoundChanged);

        RefreshFromService();
    }

    private void Update()
    {
        // Check the shared setting for external changes.
        RefreshFromService();
    }

    private void OnDisable()
    {
        if (_toggle != null)
        {
            _toggle.onValueChanged.RemoveListener(OnSoundChanged);
        }
    }

    #endregion

    #region Sound Control

    /// <summary>
    /// Handles a user interaction with this toggle.
    /// </summary>
    private void OnSoundChanged(bool soundOn)
    {
        var settings = Services.Settings;

        if (settings == null)
            return;

        // Update the shared sound preference.
        settings.SoundOn = soundOn;

        RefreshFromService();
    }

    /// <summary>
    /// Reads the shared sound state and refreshes
    /// visuals only when necessary.
    /// </summary>
    private void RefreshFromService()
    {
        var settings = Services.Settings;

        if (settings == null || _toggle == null)
            return;

        bool soundOn = settings.SoundOn;

        if (_lastSoundState == soundOn)
            return;

        _lastSoundState = soundOn;

        // Prevent recursive toggle notifications.
        _toggle.SetIsOnWithoutNotify(soundOn);

        UpdateIcon(soundOn);
    }

    #endregion

    #region Visual Updates

    private void UpdateIcon(bool soundOn)
    {
        if (_icon == null)
            return;

        Sprite targetSprite = soundOn
            ? _soundOnSprite
            : _soundOffSprite;

        if (targetSprite != null)
        {
            _icon.sprite = targetSprite;
        }
    }

    #endregion
}
