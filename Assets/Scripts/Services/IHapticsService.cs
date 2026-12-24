/// <summary>
/// The game moments that can vibrate the phone.
/// </summary>
public enum HapticType
{
    PlayerHit,
    EnemySunk,
    PlayerSunk,
    EnemyHit,
    SteeringTick,
    SteeringLimit
}

/// <summary>
/// Defines the contract for vibration feedback.
/// The game says what happened; the service decides how it feels.
/// </summary>
public interface IHapticsService
{
    // False on phones that can only turn the motor on and off: every strength feels the same.
    bool HasStrengthControl { get; }

    void Play(HapticType type);
}
