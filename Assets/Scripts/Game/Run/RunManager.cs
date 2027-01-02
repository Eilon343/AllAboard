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

    private int _plunder;   // coins from the ships sunk in this run, already saved
    private bool _adUsed;   // one rewarded ad per run, also after a Continue


    public bool HasStarted => combat.HasStarted;
    public bool IsRunOver {  get; private set; }
    public bool IsLost { get; private set; }
    public bool ContinueUsed { get; private set; }
    public int WaveIndex { get; private set; }
    public int ShipIndex { get; private set; }
    public event Action WaveChanged;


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
        EnemyType enemyType = run.waves[WaveIndex].ships[ShipIndex];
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
        combat.ReleaseCamera();
        pool.Release(sunk);
        ShipIndex++;
        if (ShipIndex < run.waves[WaveIndex].ships.Length) //more ships in the wave
        {
            SpawnShip();
            yield break;
        }
        if (WaveIndex == run.WaveCount -1) //last wave
        {
            EndRun(true);
            yield break;
        }
        yield return ChooseBooster();
        yield return new WaitForSeconds(run.breathSeconds);
        StartWave(WaveIndex + 1);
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

    //>Three different boosters, at random.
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

    private void OfferAd(int runCoins)
    {
        EconomyConfig economy = Services.Config.Economy;
        int coins = _adUsed ? 0 : runCoins * (economy.adCoinMultiplier - 1);
        resultUI.OfferAd(coins, () =>
        {
            _adUsed = true;
            Pay(coins, "ad_double", player.transform.position);
            resultUI.SetCanContinue(coinCounter.Coins >= economy.continuePrice);
        });
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // For the debug buttons (RunDebug). Not in release builds.
    public void DebugWin()
    {
        if (IsRunOver) return;
        StopAllCoroutines();
        Time.timeScale = 1f;   // the booster cards may be open
        combat.Ended -= OnFightEnded;   // this enemy pays nothing and brings no next ship
        if (combat.CurrentState == CombatEncounter.State.Fighting) combat.Enemy.TakeHit(99999);
        EndRun(true);
    }

    public void DebugLose() => player.TakeHit(99999);
#endif

    private void EndRun(bool won)
    {
        if (IsRunOver) return;   // the bonus is paid once
        IsRunOver = true;
        IsLost = !won;
        Services.Analytics?.RunEnded(won, WaveIndex + 1, (int)Time.timeSinceLevelLoad, ContinueUsed);

        EconomyConfig economy = Services.Config.Economy;
        if (won)
        {
            Pay(economy.coinsPerLevel, "run_win", player.transform.position);
            resultUI.ShowVictory(_plunder, economy.coinsPerLevel);
            OfferAd(_plunder + economy.coinsPerLevel);
            return;
        }
        int price = economy.continuePrice;
        resultUI.ShowDefeat(_plunder, !ContinueUsed, coinCounter.Coins >= price, price, Continue);
        OfferAd(_plunder);
    }

    //Once per run: pay, heal, and play this wave again from its first ship. Boosters stay.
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
