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
    public float breathSeconds = 1.5f; //pause between waves
    public int WaveCount => waves.Length;
}

[Serializable]
public class Wave
{
    public EnemyType[] ships;
}
