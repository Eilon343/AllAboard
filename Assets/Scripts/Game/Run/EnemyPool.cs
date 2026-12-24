using UnityEngine;


/// <summary>
/// Holds the enemy ships and hands one out, alive and placed. One ship for now;
/// several enemies at once later is a longer list.
/// </summary>
public class EnemyPool : MonoBehaviour
{
    [SerializeField] private ShipCombatant[] ships;
    private bool[] _inUse;

    private void Awake()
    {
        _inUse = new bool[ships.Length];
        foreach (ShipCombatant ship in ships)
            ship.gameObject.SetActive(false);   // hidden until its turn
    }

    /// <summary>A free ship, revived, at position, its bow at heading (degrees). Null if all are in use.</summary>
    public ShipCombatant Get(EnemyType enemyType ,Vector2 position, float heading)
    {
        for (int i = 0; i < ships.Length; i++)
        {
            if (_inUse[i]) continue;
            _inUse[i] = true;
            ShipCombatant ship = ships[i];
            ship.gameObject.SetActive(true);
            ship.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, heading));
            ship.Body.position = position;
            ship.Body.rotation = heading;
            ship.Body.linearVelocity = Vector2.zero;
            ship.Body.angularVelocity = 0f;
            ship.Revive();
            ship.Health.SetMaxHp(enemyType.maxHp);
            ship.GetComponent<SpriteRenderer>().sprite = enemyType.sprite;
            ship.GetComponent<ShipMotor2D>().SpeedMultiplier = enemyType.speedMultiplier;
            ship.Stats = new ShipStats
            {
                cannonDamage = enemyType.cannonDamage,
                reloadSeconds = enemyType.reloadSeconds,
                cannonRange = Services.Config.Combat.cannonRange,
                aimAssistDegrees = enemyType.aimAssistDegrees,
                warningSeconds = enemyType.warningSeconds,
            };
            return ship;
        }
        return null;
    }

    public void Release(ShipCombatant ship)
    {
        int i = System.Array.IndexOf(ships, ship);
        if (i >= 0) _inUse[i] = false;
    }
}
