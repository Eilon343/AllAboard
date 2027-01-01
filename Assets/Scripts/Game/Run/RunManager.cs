using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// The Level's game manager: runs the run. Lives only in the Level scene.
/// </summary>
public class RunManager : MonoBehaviour
{
    [SerializeField] private ShipCombatant player;
    [SerializeField] private CombatEncounter combat;
    [SerializeField] private EnemyPool pool;
    [SerializeField] private RunResultUI resultUI;
    [SerializeField] private PlayerRunStats playerStats;
    [SerializeField] private BoosterChoiceUI boosterChoiceUI;
    [SerializeField] private CoinCounter coinCounter;
    [SerializeField] private CoinFly coinFly;

    public bool HasStarted => combat.HasStarted;
    public bool IsRunOver {  get; private set; }
    public bool IsLost { get; private set; }
    public bool ContinueUsed { get; private set; }
    public bool IsEndless { get; private set; }
    public int WaveIndex { get; private set; }
    public int ShipIndex { get; private set; }
    public event Action WaveChanged;

    private int _plunder;   // coins from the ships sunk in this run, already saved

    private void Start()
    {
        combat.Ended += OnFightEnded;
        player.Sunk += OnPlayerSunk;
        StartCoroutine(Intro());
    }

    /// <summary>The camera zooms out from Home's picture before the first enemy comes.</summary>
    private IEnumerator Intro()
    {
        yield return new WaitForSeconds(Services.Config.Run.introSeconds);
        StartWave(0);
    }

    private void StartWave(int index)
    {
        WaveIndex = index;
        ShipIndex = 0;
        WaveChanged?.Invoke();
        SpawnShip();
    }

    private void SpawnShip()
    {
        RunConfig run = Services.Config.Run;
        EnemyType enemyType = run.GetWave(WaveIndex).ships[ShipIndex];
        float angle = player.Body.rotation + UnityEngine.Random.Range(-run.spawnArcDegrees, run.spawnArcDegrees);
        Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector2.up;
        Vector2 position = player.Body.position + direction * run.spawnDistance;
        float heading = Vector2.SignedAngle(Vector2.up, -direction);
        combat.Begin(pool.Get(enemyType, position, heading));
    }

    private void OnFightEnded(bool won)
    {
        if (!won) return;

        // Paid the moment the ship sinks, so quitting or sinking later never takes it back.
        int coins = Services.Config.Economy.plunderReward;
        _plunder += coins;
        Pay(coins, "ship", combat.Enemy.transform.position);

        StartCoroutine(NextShip());
    }

    private void Pay(int coins, string source, Vector3 from)
    {
        coinCounter.AddHidden(coins);   // saves on the phone at once
        coinFly.Play(from, coins);
        Services.Analytics?.CoinsEarned(coins, source);
    }


    private IEnumerator NextShip()
    {
        RunConfig run = Services.Config.Run;
        ShipCombatant sunk = combat.Enemy;
        yield return new WaitForSeconds(run.delayAfterSink);
        pool.Release(sunk);

        ShipIndex++;
        if (ShipIndex < run.GetWave(WaveIndex).ships.Length) //more ships in the wave
        {
            SpawnShip();
            yield break;
        }
        if (!IsEndless && WaveIndex == run.WaveCount - 1) //last wave
        {
            EndRun(true);
            yield break;
        }
        if (IsEndless)
            player.Health.AddHP(Mathf.RoundToInt(player.Health.MaxHp * run.endlessHealPrecent));

        yield return NextWave();
    }

    private IEnumerator NextWave()
    {
        yield return ChooseBooster();
        yield return new WaitForSeconds(Services.Config.Run.breathSeconds);
        StartWave(WaveIndex + 1);
    }

    //From the Victory screen: full HP, a booster, and on to wave 6.
    public void EnterEndless()
    {
        if (!IsRunOver || IsLost || IsEndless) return;//only after a win, and only once

        IsEndless = true;
        IsRunOver = false;
        _plunder = 0;
        player.Revive();//full hp 
        StartCoroutine(NextWave());
    }
    private IEnumerator ChooseBooster()
    {
        bool picked = false;
        Time.timeScale = 0f;
        boosterChoiceUI.Show(DrawBoosters(), booster =>
        {
            playerStats.Add(booster);
            picked = true;
        });
        yield return new WaitUntil(() => picked);
        Time.timeScale = 1f;
    }

    /// <summary>Three different boosters, at random.</summary>
    private static BoosterType[] DrawBoosters()
    {
        var all = new List<BoosterType>((BoosterType[])Enum.GetValues(typeof(BoosterType)));
        while (all.Count > 3) all.RemoveAt(UnityEngine.Random.Range(0, all.Count));
        return all.ToArray();
    }

    private void OnPlayerSunk(ShipCombatant ship)
    {
        if (IsRunOver) return;
        StopAllCoroutines();
        EndRun(false);
    }

    private void EndRun(bool won)
    {
        if (IsRunOver) return;   // the bonus is paid once
        IsRunOver = true;
        IsLost = !won;
        if (!IsEndless)
            Services.Analytics?.RunEnded(won, WaveIndex + 1, (int)Time.timeSinceLevelLoad, ContinueUsed);

        EconomyConfig economy = Services.Config.Economy;
        if (won)
        {
            Pay(economy.coinsPerLevel, "run_win", player.transform.position);
            resultUI.ShowVictory(_plunder, economy.coinsPerLevel, EnterEndless);
            return;
        }
        int price = economy.continuePrice;
        resultUI.ShowDefeat(_plunder, !ContinueUsed, coinCounter.Coins >= price, price, Continue);
    }

    /// <summary>Once per run: pay, heal, and play this wave again from its first ship. Boosters stay.</summary>
    public void Continue()
    {
        int price = Services.Config.Economy.continuePrice;
        if (!IsLost || ContinueUsed || coinCounter.Coins < price) return;
        ContinueUsed = true;
        IsRunOver = false;
        IsLost = false;
        coinCounter.Add(-price);
        player.Revive();
        pool.Release(combat.Enemy);
        StartWave(WaveIndex);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (combat != null)
            combat.Ended -= OnFightEnded;
        if (player != null)
            player.Sunk -= OnPlayerSunk;
    }
}
