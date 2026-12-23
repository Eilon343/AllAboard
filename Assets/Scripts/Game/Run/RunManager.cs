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
    [SerializeField] private EncounterResultUI resultUI;
    [SerializeField] private PlayerRunStats playerStats;
    [SerializeField] private BoosterChoiceUI boosterChoiceUI;

    public bool HasStarted => combat.HasStarted;
    public bool IsRunOver {  get; private set; }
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
        if (won)
            StartCoroutine(NextShip()); 
    }


    private IEnumerator NextShip()
    {
        RunConfig run = Services.Config.Run;
        ShipCombatant sunk = combat.Enemy;
        yield return new WaitForSeconds(run.delayAfterSink);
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
        IsRunOver = true;
        resultUI.Show("Run", won, 0, 0);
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
