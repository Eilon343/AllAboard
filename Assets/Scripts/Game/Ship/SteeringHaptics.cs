using UnityEngine;

/// <summary>
/// Makes the ship's wheel feel like a real one: a light tick at every notch,
/// and a stronger bump when it cannot turn any further.
/// Only reads ShipWheelInput, so the steering itself does not change.
/// </summary>
[RequireComponent(typeof(ShipWheelInput))]
public sealed class SteeringHaptics : MonoBehaviour
{
    #region Inspector References

    [Header("Feel")]
    [Tooltip("Degrees between two ticks. 45 = eight ticks in a full turn.")]
    [SerializeField, Min(5f)] private float _notchDegrees = 45f;

    [Tooltip("Shortest time between two ticks. A very fast turn would feel like one long buzz.")]
    [SerializeField, Min(0f)] private float _minTickSeconds = 0.06f;

    #endregion

    #region Private Fields

    private ShipWheelInput _wheel;
    private float _notchAngle;       // the angle of the last notch we passed
    private bool _atLimit;
    private float _nextTickTime;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        _wheel = GetComponent<ShipWheelInput>();
    }

    private void Update()
    {
        float angle = _wheel.CurrentAngle;
        bool atLimit = Mathf.Abs(angle) >= _wheel.MaxAngle;

        // A full notch away from the last one. A finger that trembles in one place never gets that far.
        bool passedNotch = Mathf.Abs(angle - _notchAngle) >= _notchDegrees;

        // Only under the player's finger: the wheel returns to the center silently.
        if (_wheel.IsDragging)
            Feel(passedNotch, atLimit);

        if (passedNotch)
            _notchAngle = Mathf.Round(angle / _notchDegrees) * _notchDegrees;

        _atLimit = atLimit;
    }

    #endregion

    #region Vibration

    private void Feel(bool passedNotch, bool atLimit)
    {
        // Once, on arrival. Holding the wheel at the limit stays quiet.
        if (atLimit && !_atLimit)
        {
            Services.Haptics?.Play(HapticType.SteeringLimit);
            return;
        }

        if (!passedNotch || atLimit || Time.unscaledTime < _nextTickTime)
            return;

        _nextTickTime = Time.unscaledTime + _minTickSeconds;
        Services.Haptics?.Play(HapticType.SteeringTick);
    }

    #endregion
}
