using UnityEngine;

/// <summary>
/// Turns combat events into vibration.
/// Only listens to ShipCombatant, so the combat code stays unchanged.
/// </summary>
public sealed class CombatHaptics : MonoBehaviour
{
    #region Inspector References

    [Header("Ships")]
    [SerializeField] private ShipCombatant _player;
    [SerializeField] private ShipCombatant _enemy;

    [Header("Feel")]
    [Tooltip("Shortest time between two hit vibrations. The cannons of one volley land almost together.")]
    [SerializeField] private float _hitCooldownSeconds = 0.2f;

    #endregion

    #region Private Fields

    // Game time from which the next hit may vibrate.
    private float _nextHitTime;
    private float _nextEnemyHitTime;

    #endregion

    #region Unity Lifecycle

    private void OnEnable()
    {
        _player.Damaged += OnPlayerDamaged;
        _player.Sunk += OnPlayerSunk;
        _enemy.Damaged += OnEnemyDamaged;
        _enemy.Sunk += OnEnemySunk;
    }

    private void OnDisable()
    {
        _player.Damaged -= OnPlayerDamaged;
        _player.Sunk -= OnPlayerSunk;
        _enemy.Damaged -= OnEnemyDamaged;
        _enemy.Sunk -= OnEnemySunk;
    }

    #endregion

    #region Combat Events

    /// <summary>
    /// The player lost HP.
    /// </summary>
    private void OnPlayerDamaged(int amount)
    {
        // On the last hit, Sunk is raised before Damaged.
        // Without this check the short hit would cut off the sinking vibration.
        if (_player.IsSunk || Time.time < _nextHitTime)
            return;

        _nextHitTime = Time.time + _hitCooldownSeconds;

        Services.Haptics?.Play(HapticType.PlayerHit);
    }

    /// <summary>
    /// The player's cannons hit. The same rules as for the player's own ship.
    /// </summary>
    private void OnEnemyDamaged(int amount)
    {
        if (_enemy.IsSunk || Time.time < _nextEnemyHitTime)
            return;

        _nextEnemyHitTime = Time.time + _hitCooldownSeconds;

        Services.Haptics?.Play(HapticType.EnemyHit);
    }

    private void OnPlayerSunk(ShipCombatant ship)
    {
        Services.Haptics?.Play(HapticType.PlayerSunk);
    }

    private void OnEnemySunk(ShipCombatant ship)
    {
        Services.Haptics?.Play(HapticType.EnemySunk);
    }

    #endregion
}
