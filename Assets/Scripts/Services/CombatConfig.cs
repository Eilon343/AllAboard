using UnityEngine;

[CreateAssetMenu(menuName = "Game/CombatConfig")]
public class CombatConfig : ScriptableObject
{
    [Header("Ranges")]
    public float engageRange = 9f;
    public float disengageRange = 14f;
    public float escapeSeconds = 5f;
    [Header("Cannons")]
    public float cannonRange = 8f;
    public float cannonBallSpeed = 14f;
    public float broadsideArcDegrees = 35f;
    public int cannonsPerSide = 2;
    [Header("Player")]
    public float playerReloadSeconds = 1.5f;
    public int playerCannonDamage = 8;
    public float aimAssistDegrees = 10f;
    [Header("Enemy")]
    public float enemyReloadSeconds = 2.2f;
    public int enemyMaxHp = 80;
    public int enemyCannonDamage = 5;
}
