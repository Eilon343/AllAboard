using System;
using UnityEngine;


/// <summary>
/// Runs the fight between the player and one enemy. RunManager hands the enemy in with Begin
/// and hears the result through Ended.
/// </summary>

public sealed class CombatEncounter : MonoBehaviour
{
    [SerializeField] private ShipCombatant player;
    [SerializeField] private Broadside[] playerBroadsides;
    [SerializeField] private ShipCameraFollow cameraFollow;
    public enum State { Idle, Fighting, Over }
    public State CurrentState { get; private set; }
    /// <summary>True once a fight has started in this run; an escape does not reset it.</summary>
    public bool HasStarted { get; private set; }
    /// <summary>True once this run has a result, from the fight or the Friendly encounter.</summary>
    public ShipCombatant Enemy { get; private set; }

    public event Action<bool> Ended;

    private EnemyPilot _pilot;
    private Broadside[] _enemyBroadsides;
    private float _fightStartTime;

    private void Start()
    {
        player.Sunk += OnPlayerSunk;
    }

    public void Begin(ShipCombatant enemy)
    {
        if (Enemy != null) Enemy.Sunk -= OnEnemySunk; //the last enemy is not ours anymore
        Enemy = enemy;
        Enemy.Sunk += OnEnemySunk;
        _pilot = enemy.GetComponent<EnemyPilot>();
        _enemyBroadsides = enemy.GetComponentsInChildren<Broadside>();
        HasStarted = true;
        _fightStartTime = Time.timeSinceLevelLoad;
        Services.Analytics?.EncounterStarted((int)_fightStartTime);
        CurrentState = State.Fighting;
        cameraFollow.Focus = enemy.transform;
        SetFiring(playerBroadsides, enemy, true);
        SetFiring(_enemyBroadsides, player, true);
        _pilot.Target = player;
        _pilot.Hunting = true;
    }
    private void OnEnemySunk(ShipCombatant ship) => End(true);
    private void OnPlayerSunk(ShipCombatant ship) => End(false);

    private void End(bool won)
    {
        if (CurrentState != State.Fighting) return; //already eneded or no fight yet
        CurrentState = State.Over;
        cameraFollow.Focus = null;
        SetFiring(playerBroadsides, Enemy, false);
        SetFiring(_enemyBroadsides, player, false);
        _pilot.Hunting = false;

        Services.Analytics?.EncounterCompleted(won, (int)(Time.timeSinceLevelLoad - _fightStartTime), won ? player.Health.CurrentHp : 0, Services.Save.GetInt(UpgradeButton.LevelKey));
        Ended?.Invoke(won);
    }

    private void SetFiring(Broadside[] sides, ShipCombatant target, bool on)
    {
        foreach (var broadside in sides)
        {
            broadside.Target = target;
            broadside.Firing = on;
        }
    }

    private void OnDestroy()
    {
        player.Sunk -= OnPlayerSunk;
        if (Enemy != null)
            Enemy.Sunk -= OnEnemySunk;
    }
}
