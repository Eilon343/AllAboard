using UnityEngine;

[CreateAssetMenu(menuName = "Game/EnemyType")]
public class EnemyType : ScriptableObject
{
    public Sprite sprite;
    public int maxHp = 80;
    [Header("Fight")]
    public int cannonDamage = 5;
    public float reloadSeconds = 2.2f;
    public float aimAssistDegrees = 25f;   // higher = more accurate
    public float warningSeconds = 0.6f;    // blink before a volley
    public float speedMultiplier = 1f;
}
