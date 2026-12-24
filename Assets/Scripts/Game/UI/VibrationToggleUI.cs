using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays and controls the vibration preference in Settings.
/// </summary>
[RequireComponent(typeof(Toggle))]
public sealed class VibrationToggleUI : MonoBehaviour
{
    #region Inspector References

    [Header("Visuals")]
    [SerializeField] private Image _icon;
    [SerializeField] private Sprite _vibrationOnSprite;
    [SerializeField] private Sprite _vibrationOffSprite;

    #endregion

    #region Private Fields

    private Toggle _toggle;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        _toggle = GetComponent<Toggle>();
    }

    // Runs every time the Settings panel opens, so the toggle always shows the saved value.
    private void OnEnable()
    {
        _toggle.onValueChanged.AddListener(OnVibrationChanged);

        Refresh();
    }

    private void OnDisable()
    {
        _toggle.onValueChanged.RemoveListener(OnVibrationChanged);
    }

    #endregion

    #region Vibration Control

    /// <summary>
    /// Saves the player's choice. The haptics service reads it before every vibration.
    /// </summary>
    private void OnVibrationChanged(bool vibrationOn)
    {
        if (Services.Settings == null)
            return;

        Services.Settings.VibrationOn = vibrationOn;

        Refresh();
    }

    /// <summary>
    /// Shows the saved value on the toggle and its icon.
    /// </summary>
    private void Refresh()
    {
        // Null when Home runs without Bootstrap.
        if (Services.Settings == null)
            return;

        bool vibrationOn = Services.Settings.VibrationOn;

        // Without notify: showing the value must not count as a tap.
        _toggle.SetIsOnWithoutNotify(vibrationOn);

        _icon.sprite = vibrationOn
            ? _vibrationOnSprite
            : _vibrationOffSprite;
    }

    #endregion
}
