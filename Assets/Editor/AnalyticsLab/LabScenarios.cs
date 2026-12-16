using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Plays one run through the real scenes and buttons, and writes down what the game state says should be reported.
// Nothing here sends an analytics event: only the game does.
public sealed class LabScenarios
{
    readonly LabRun _run;
    readonly Action<string> _stage;

    CombatEncounter _combat;
    ShipCombatant _player, _enemy;
    LabWheel _wheel;
    float _fightStart;
    int _levelBefore, _coinsBefore;

    // Filled in at the moment a ship sinks, after CombatEncounter has handled it.
    bool? _won;
    int _hpAtEnd, _coinsAtEnd;
    float _endTime;

    static int SavedCoins => Services.Save.GetInt(CoinCounter.Key);
    static int SavedLevel => Services.Save.GetInt(UpgradeButton.LevelKey);
    static EconomyConfig Economy => Services.Config.Economy;

    public LabScenarios(LabRun run, Action<string> stage) => (_run, _stage) = (run, stage);

    public IEnumerator Play()
    {
        _stage("Going Home");
        if (SceneManager.GetActiveScene().name != "Home") SceneManager.LoadScene("Home");   // the run before failed
        yield return WaitForHome();
        Prepare();

        switch (_run.Scenario)
        {
            case LabScenario.Victory: yield return Victory(); break;
            case LabScenario.Defeat: yield return Defeat(); break;
            case LabScenario.QuitBeforeCombat: yield return QuitBeforeCombat(); break;
            case LabScenario.QuitDuringCombat: yield return QuitDuringCombat(); break;
            case LabScenario.EscapeAndReengage: yield return EscapeAndReengage(); break;
            case LabScenario.UpgradePurchase: yield return Upgrade(canPay: true); break;
            case LabScenario.InsufficientFunds: yield return Upgrade(canPay: false); break;
        }

        yield return Seconds(0.5f);   // a late duplicate would show up here
    }

    // The starting point of the run, in the isolated test save only (the runner has just checked that).
    void Prepare()
    {
        int cost = Economy.UpgradeCost(_run.UpgradeLevel);
        int coins = _run.Scenario switch
        {
            LabScenario.UpgradePurchase => cost + _run.Coins,
            LabScenario.InsufficientFunds => Mathf.Max(0, cost - 1 - _run.Coins),
            _ => _run.Coins
        };
        Services.Save.SetInt(UpgradeButton.LevelKey, _run.UpgradeLevel);
        Services.Save.SetInt(CoinCounter.Key, coins);
        Services.PlayerHealth.SetMaxHp(Economy.MaxHp(_run.UpgradeLevel));
        Services.PlayerHealth.RestoreHP();
        Find<CoinCounter>().Show();
        Find<UpgradeButton>().Show();
        _levelBefore = _run.UpgradeLevel;
        _coinsBefore = coins;
    }

    IEnumerator Victory()
    {
        yield return EnterLevel();
        yield return Engage();
        _stage("Fighting to win");
        while (_won == null)
        {
            SteerBroadside();
            yield return null;
        }
        if (_won == false) throw new LabException("the player lost a fight that should be won");
        yield return FinishFight();
    }

    IEnumerator Defeat()
    {
        yield return EnterLevel();
        yield return Engage();
        _stage("Fighting to lose");
        float until = Time.time + 2f + 2f * _run.Delay;   // too short for the player to sink the enemy first
        while (Time.time < until && _won == null)
        {
            SteerBroadside();
            yield return null;
        }
        // The method a cannonball calls, with enough damage to sink. From there the defeat is the game's own.
        if (_won == null) _player.TakeHit(_player.Health.CurrentHp);
        if (_won != false) throw new LabException("the player should have been sunk");
        yield return FinishFight();
    }

    IEnumerator QuitBeforeCombat()
    {
        yield return EnterLevel();
        _stage("Sailing on Friendly");
        yield return Seconds(0.5f + _run.Delay);
        Check(!_combat.HasStarted, "a fight started on Friendly");
        yield return QuitLevel(hadEncounter: false);
    }

    IEnumerator QuitDuringCombat()
    {
        yield return EnterLevel();
        yield return Engage();
        _stage("Fighting, then quitting");
        float until = Time.time + 1f + 2f * _run.Delay;
        while (Time.time < until && _won == null)
        {
            SteerBroadside();
            yield return null;
        }
        if (_won != null) throw new LabException("the fight ended before the quit");
        yield return QuitLevel(hadEncounter: true);
    }

    IEnumerator EscapeAndReengage()
    {
        yield return EnterLevel();
        yield return Engage();
        _stage("Escaping");
        while (_combat.CurrentState != CombatEncounter.State.Idle)
        {
            if (_won != null) throw new LabException("the fight ended before the escape");
            _wheel.SteerTowards(_player.transform, -ToEnemy);
            yield return null;
        }
        _stage("Sailing back into range");
        while (_combat.CurrentState != CombatEncounter.State.Fighting)
        {
            _wheel.SteerTowards(_player.transform, ToEnemy);
            yield return null;
        }
        yield return Seconds(0.5f);
        if (_won != null) throw new LabException("the fight ended before the quit");
        yield return QuitLevel(hadEncounter: true);   // still one encounter_started: it is the same encounter
    }

    IEnumerator Upgrade(bool canPay)
    {
        _stage(canPay ? "Buying an upgrade" : "Trying to buy without enough coins");
        int price = Economy.UpgradeCost(_levelBefore);
        Click("BTN_UpgradeHealth");
        yield return null;

        int expectedLevel = canPay ? _levelBefore + 1 : _levelBefore;
        Check(SavedLevel == expectedLevel, $"upgrade level is {SavedLevel}, expected {expectedLevel}");
        Check(SavedCoins == _coinsBefore - (canPay ? price : 0), $"coins went from {_coinsBefore} to {SavedCoins}, price {price}");
        Check(Services.PlayerHealth.MaxHp == Economy.MaxHp(expectedLevel), $"max HP is {Services.PlayerHealth.MaxHp}");
        if (canPay)
            Expect(AnalyticsEventNames.UpgradeBought, ("upgrade_id", "hp"), ("new_level", SavedLevel),
                ("price", _coinsBefore - SavedCoins), ("coins_left", SavedCoins));
    }

    IEnumerator EnterLevel()
    {
        _stage("Opening Level");
        Expect(AnalyticsEventNames.LevelStarted, ("upgrade_level", SavedLevel), ("coins", SavedCoins));
        Click("PlayButton");
        while (SceneManager.GetActiveScene().name != "Level") yield return null;
        yield return null;
        yield return null;   // every Start in the scene has run, so CombatEncounter hears Sunk before we do

        _combat = Find<CombatEncounter>();
        _enemy = Find<EnemyPilot>().GetComponent<ShipCombatant>();
        _player = GameObject.Find("PlayerShip")?.GetComponent<ShipCombatant>();
        if (_player == null || _enemy == null) throw new LabException("the two ships were not found in Level");
        _player.Sunk += OnSunk;
        _enemy.Sunk += OnSunk;
        _wheel = new LabWheel(Find<ShipWheelInput>());
    }

    void OnSunk(ShipCombatant ship)
    {
        if (_won != null) return;
        _won = ship == _enemy;
        _hpAtEnd = _player.Health.CurrentHp;
        _coinsAtEnd = SavedCoins;
        _endTime = Time.timeSinceLevelLoad;
    }

    IEnumerator Engage()
    {
        _stage("Starting the fight");
        var mode = Find<EncounterModeUI>().GetComponent<Toggle>();
        if (!mode.interactable) throw new LabException("the Friendly/Aggressive toggle is locked");
        mode.isOn = false;   // Aggressive
        while (_combat.CurrentState != CombatEncounter.State.Fighting)
        {
            _wheel.SteerTowards(_player.transform, ToEnemy);
            yield return null;
        }
        _fightStart = Time.timeSinceLevelLoad;
        Expect(AnalyticsEventNames.EncounterStarted, ("time_sec", (int)_fightStart));
    }

    // After a result: check the reward against the save, then leave with the popup's button.
    IEnumerator FinishFight()
    {
        bool won = _won == true;
        int earned = _coinsAtEnd - _coinsBefore;
        int reward = won ? Economy.coinsPerLevel + Economy.plunderReward : 0;
        Check(_combat.CurrentState == CombatEncounter.State.Over, "the fight is not over after a ship sank");
        Check(earned == reward, $"coins changed by {earned}, expected {reward}");
        Expect(AnalyticsEventNames.EncounterCompleted, ("won", won), ("time_sec", (int)(_endTime - _fightStart)),
            ("player_hp_left", won ? _hpAtEnd : 0), ("upgrade_level", SavedLevel));
        if (won) Expect(AnalyticsEventNames.CoinsEarned, ("amount", earned), ("source", "combat_win"));

        _stage("Closing the result");
        yield return Seconds(0.5f);
        Click("BTN_ReturnHome");
        yield return WaitForHome();
        Check(SavedCoins == _coinsAtEnd, "coins changed again after the result");
    }

    IEnumerator QuitLevel(bool hadEncounter)
    {
        _stage("Quitting to Home");
        Expect(AnalyticsEventNames.LevelQuit, ("time_sec", (int)Time.timeSinceLevelLoad), ("had_encounter", hadEncounter));
        Click("BTN_Back");
        yield return WaitForHome();
        Check(SavedCoins == _coinsBefore, $"coins went from {_coinsBefore} to {SavedCoins} on a quit");
    }

    Vector2 ToEnemy => _enemy.Body.position - _player.Body.position;

    // Sail around the enemy at cannon range with it beside us, as EnemyPilot does: the broadsides fire by themselves.
    void SteerBroadside()
    {
        const float distance = 6f;
        Vector2 to = ToEnemy;
        Vector2 direction = to.normalized;
        bool onLeft = Vector2.SignedAngle(_player.transform.up, to) > 0f;
        Vector2 tangent = onLeft ? new Vector2(direction.y, -direction.x) : new Vector2(-direction.y, direction.x);
        float pull = Mathf.Clamp((to.magnitude - distance) / distance * 2f, -1f, 1f);
        _wheel.SteerTowards(_player.transform, tangent + direction * pull);
    }

    static IEnumerator WaitForHome()
    {
        while (SceneManager.GetActiveScene().name != "Home") yield return null;
        yield return null;
        yield return null;
    }

    static IEnumerator Seconds(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }

    // A tap on a real button: it runs whatever the scene wired to it, and only if it is active and interactable.
    static void Click(string buttonName)
    {
        var target = GameObject.Find(buttonName);
        var button = target != null ? target.GetComponent<Button>() : null;
        if (button == null || !button.IsInteractable()) throw new LabException($"{buttonName} is not on screen or not interactable");
        ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
    }

    static T Find<T>() where T : Object
    {
        var found = Object.FindAnyObjectByType<T>();
        return found != null ? found : throw new LabException($"{typeof(T).Name} was not found in the scene");
    }

    void Expect(string name, params (string key, object value)[] parameters) =>
        _run.Expected.Add(new LabEvent(name, parameters));

    void Check(bool ok, string problem)
    {
        if (!ok) _run.Errors.Add(problem);
    }
}

// This run failed; the batch goes on with the next one.
public sealed class LabException : Exception
{
    public LabException(string message) : base(message) { }
}
