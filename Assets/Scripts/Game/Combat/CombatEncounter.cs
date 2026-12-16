using UnityEngine;
using UnityEngine.UI;

public sealed class CombatEncounter : MonoBehaviour
{
    [SerializeField] private ShipCombatant player;
    [SerializeField] private ShipCombatant enemy;
    [SerializeField] private Broadside[] playerBroadsides;
    [SerializeField] private Broadside[] enemyBroadsides;
    [SerializeField] private EnemyPilot pilot;
    [SerializeField] private Toggle modeToggle;
    [SerializeField] private EncounterResultUI resultUI;
    [SerializeField] private CoinCounter coinCounter;
    [SerializeField] private EncounterShip encounterShip;
    [SerializeField] private ShipCameraFollow cameraFollow;
    public enum State { Idle, Fighting, OutOfRange, Over }
    public State CurrentState { get; private set; }
    /// <summary>True once a fight has started in this run; an escape does not reset it.</summary>
    public bool HasStarted { get; private set; }
    /// <summary>True once this run has a result, from the fight or the Friendly encounter.</summary>
    public bool IsRunOver => CurrentState == State.Over || encounterShip.IsResolved;
    private float _escapeTimer;
    private float _fightStartTime;

    private void Start()
    {
        player.Sunk += OnPlayerSunk;
        enemy.Sunk += OnEnemySunk;
    }
    private void OnEnemySunk(ShipCombatant ship) => End(true);

    private void OnPlayerSunk(ShipCombatant ship) => End(false);
    private void Update()
    {
        //encounter ended, nothing do to
        if (CurrentState == State.Over)
            return;
        float distance = Vector2.Distance(player.Body.position, enemy.Body.position);
        var combat = Services.Config.Combat;
        //logic for each state in the state machine
        switch (CurrentState)
        {
            //checking if combat intiated then starting it
            case State.Idle:
                if (!modeToggle.isOn && !encounterShip.IsResolved && distance <= combat.engageRange)
                    StartFight();
                return;
            //while fighting check if the fighting ends
            case State.Fighting:
                if (distance > combat.disengageRange)
                {
                    CurrentState = State.OutOfRange;
                    _escapeTimer = 0f;
                    SetFiring(playerBroadsides, enemy, false);
                    SetFiring(enemyBroadsides, player, false);
                    return;
                }
                return;
            //if player out of range check if he back to range or escaping
            case State.OutOfRange:
                _escapeTimer += Time.deltaTime;
                //player got back to combat range
                if (distance <= combat.disengageRange)
                {
                    CurrentState = State.Fighting;
                    _escapeTimer = 0f;
                    SetFiring(playerBroadsides, enemy, true);
                    SetFiring(enemyBroadsides, player, true);
                    return;
                }
                //player is out of combat range (trying to escape...)
                else if (_escapeTimer >= combat.escapeSeconds)
                {
                    Escape();
                }
                return;
        }
    }

    private void StartFight()
    {
        if (!HasStarted)   // fighting again after an escape is the same encounter
        {
            HasStarted = true;
            _fightStartTime = Time.timeSinceLevelLoad;
            Services.Analytics?.EncounterStarted((int)_fightStartTime);
        }
        cameraFollow.Focus = enemy.transform;
        CurrentState = State.Fighting;
        modeToggle.interactable = false;
        SetFiring(playerBroadsides, enemy, true);
        SetFiring(enemyBroadsides, player, true);
        pilot.Target = player;
        pilot.Hunting = true;
    }

    private void SetFiring(Broadside[] sides, ShipCombatant target, bool on)
    {
        foreach (var broadside in sides)
        {
            broadside.Target = target;
            broadside.Firing = on;
        }
    }

    private void Escape()
    {
        cameraFollow.Focus = null;
        CurrentState = State.Idle;
        SetFiring(playerBroadsides, enemy, false);
        SetFiring(enemyBroadsides, player, false);
        pilot.Hunting = false;
        modeToggle.interactable = true;
    }

    private void End(bool won)
    {
        if (CurrentState == State.Over)
            return;
        cameraFollow.Focus = null;
        CurrentState = State.Over;
        SetFiring(playerBroadsides, enemy, false);
        SetFiring(enemyBroadsides, player, false);
        pilot.Hunting = false;

        if (HasStarted)   // the debug keys can sink the player before any fight
            Services.Analytics?.EncounterCompleted(
                won,
                (int)(Time.timeSinceLevelLoad - _fightStartTime),
                won ? player.Health.CurrentHp : 0,
                Services.Save.GetInt(UpgradeButton.LevelKey));

        if (won)
        {
            var economy = Services.Config.Economy;
            int reward = economy.coinsPerLevel + economy.plunderReward;
            coinCounter.Add(reward);
            Services.Analytics?.CoinsEarned(reward, "combat_win");
            resultUI.Show("Aggressive", true, economy.coinsPerLevel, economy.plunderReward);
        }
        else
        {
            resultUI.Show("Aggressive", false, 0, 0);
        }
    }

    private void OnDestroy()
    {
        player.Sunk -= OnPlayerSunk;
        enemy.Sunk -= OnEnemySunk;
    }
}
