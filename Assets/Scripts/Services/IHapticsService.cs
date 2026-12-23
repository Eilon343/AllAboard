/// <summary>
/// The game moments that can vibrate the phone.
/// </summary>
public enum HapticType
{
    PlayerHit,
    EnemySunk,
    PlayerSunk
}

/// <summary>
/// Defines the contract for vibration feedback.
/// The game says what happened; the service decides how it feels.
/// </summary>
public interface IHapticsService
{
    void Play(HapticType type);
}
