using UnityEngine;

[CreateAssetMenu(menuName = "Game/CombatConfig")]
public class CombatConfig : ScriptableObject
{
    [Header("Cannons")]
    public float cannonRange = 8f;
    public float cannonBallSpeed = 14f;
    public float broadsideArcDegrees = 35f;
    public int cannonsPerSide = 2;
    [Header("Player")]
    public float playerReloadSeconds = 1.5f;
    public int playerCannonDamage = 8;
    public float aimAssistDegrees = 20f;
    public float playerArcDegrees = 20f;
    [Header("Enemy")]
    public int enemyMaxHp = 80; //until EnemyPool gives the ship its EnemyType
    [Header("Enemy manoevures")]
    public float manoeuvreMinSeconds = 3f;    // shortest time in one manoeuvre
    public float manoeuvreMaxSeconds = 6f;    // longest time in one manoeuvre
    public float orbitMinDistance = 4f;       // closest orbit
    public float orbitMaxDistance = 7f;       // widest orbit, keep below cannonRange
    public float pullBackDistance = 10f;      // how far Pull back goes
}
