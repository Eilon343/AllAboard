using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/RunConfig")]
public class RunConfig : ScriptableObject
{
    [Header("Spawning")]
    public float spawnDistance = 14f; //from the player, outside the widest camera view
    public float spawnArcDegrees = 60f; //to each side of the player's bow; an enemy behind the player never catches up
    public float delayAfterSink = 1.6f; //the sink effect takes 1.5s
    [Header("Waves")]
    public Wave[] waves;
    public float introSeconds = 1.5f; //the camera zooms out before wave 1
    public float breathSeconds = 1.5f; //pause between waves
    public int WaveCount => waves.Length;
    [Header("Boosters")]
    public float repairPercent = 0.4f;
    public float damageBoost = 0.2f; //+20%
    public float reloadBoost = 0.15f; //-15%
    public float speedBoost = 0.1f; //+10%
    public float rangeBoost = 1f;

    public float DamageMultiplier(int count) => 1f + damageBoost * count;
    public float ReloadMultiplier(int count) => Mathf.Pow(1f - reloadBoost, count); //never reaches zero
    public float SpeedMultiplier(int count) => 1f + speedBoost * count;
    public float RangeBonus(int count) => rangeBoost * count;
}

[Serializable]
public class Wave
{
    public EnemyType[] ships;
}
