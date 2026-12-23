using UnityEngine;
using System.Collections.Generic;


/// <summary>
/// The player's numbers in this run: CombatConfig plus the boosters picked so far.
/// Lives on the player's ship, so every run starts clean.
/// </summary>
[RequireComponent(typeof(ShipCombatant), typeof(ShipMotor2D))]
public class PlayerRunStats : MonoBehaviour
{
    private readonly Dictionary<BoosterType, int> _counts = new();
    private ShipCombatant _ship;
    private ShipMotor2D _motor;

    private void Awake()
    {
        _ship = GetComponent<ShipCombatant>();
        _motor = GetComponent<ShipMotor2D>();
        Apply();
    }

    public int Count(BoosterType type) => _counts.TryGetValue(type, out int count) ? count : 0;

    public void Add(BoosterType type)
    {
        RunConfig run = Services.Config.Run;
        if (type == BoosterType.Repair) //heals once, nothing to remember
        {
            _ship.Health.AddHP(Mathf.RoundToInt(_ship.Health.MaxHp * run.repairPercent));
            return;
        }
        _counts[type] = Count(type) + 1;
        Apply();
    }

    private void Apply()
    {
        CombatConfig combat = Services.Config.Combat;
        RunConfig run = Services.Config.Run;
        _ship.Stats = new ShipStats
        {
            cannonDamage = Mathf.RoundToInt(combat.playerCannonDamage * run.DamageMultiplier(Count(BoosterType.Damage))),
            reloadSeconds = combat.playerReloadSeconds * run.ReloadMultiplier(Count(BoosterType.Reload)),
            cannonRange = combat.cannonRange + run.RangeBonus(Count(BoosterType.Range)),
            aimAssistDegrees = combat.aimAssistDegrees
        };
        _motor.SpeedMultiplier = run.SpeedMultiplier(Count(BoosterType.Speed));
    }
}
