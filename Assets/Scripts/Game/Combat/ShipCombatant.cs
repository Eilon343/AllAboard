using UnityEngine;
using System;

[RequireComponent(typeof(Rigidbody2D))]
public class ShipCombatant : MonoBehaviour
{
    [SerializeField] private Team team;
    public Team Team => team;
    public ShipHealth Health { get; private set; }
    public ShipStats Stats { get; set; }
    public Rigidbody2D Body { get; private set; }
    public bool IsSunk { get; private set; }
    public event Action<ShipCombatant> Sunk;
    public event Action<int> Damaged;
    public event Action<ShipCombatant> Revived;
    public void TakeHit(int damage)
    {
        if (IsSunk) return;   // already sunk, nothing to do
        int before = Health.CurrentHp;
        Health.HitHP(damage);
        int taken = before - Health.CurrentHp;   // less than damage if the hit sank the ship
        if (taken > 0) Damaged?.Invoke(taken);
    }

    private void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        if (team == Team.Player)
        {
            Health = Services.PlayerHealth;
            Health.RestoreHP();
            CombatConfig combat = Services.Config.Combat;
            Stats = new ShipStats
            {
                cannonDamage = combat.playerCannonDamage,
                reloadSeconds = combat.playerReloadSeconds,
                cannonRange = combat.cannonRange,
                aimAssistDegrees = combat.aimAssistDegrees
            };
        }
        else
        {
            Health = new ShipHealth(Services.Config.Combat.enemyMaxHp);
        }
        Health.Changed += OnHealthChanged;
    }

    private void OnHealthChanged()
    {
        if (IsSunk || !Health.IsDestroyed) return;   // not sunk yet, nothing to do

        IsSunk = true;

        var motor = GetComponent<ShipMotor2D>();
        if (motor != null) motor.enabled = false;
        Body.linearVelocity = Vector2.zero;
        Body.angularVelocity = 0f;

        Sunk?.Invoke(this);
    }

    public void Revive()
    {
        Health.RestoreHP();
        IsSunk = false;
        var motor = GetComponent <ShipMotor2D>();
        if (motor != null) motor.enabled = true;
        Revived?.Invoke(this);
    }


    private void OnDestroy()
    {
        if (Health != null) Health.Changed -= OnHealthChanged;
    }
}
