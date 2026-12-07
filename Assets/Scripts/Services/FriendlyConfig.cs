using UnityEngine;

[CreateAssetMenu(menuName = "Game/FriendlyConfig")]
public class FriendlyConfig : ScriptableObject
{
    [Header("Circle")]
    public float friendlyRadius = 4f;

    [Header("Flee")]
    public float fleeReactionSeconds = 1f;
    [Range(0f, 1f)] public float fleeSpeedRatio = 0.8f;
    public float zigzagAngle = 40f;
    public float zigzagIntervalMin = 1.5f;
    public float zigzagIntervalMax = 2.5f;

    [Header("Friendship bar")]
    public float friendlyRequiredSeconds = 6f;
    public float friendlyTimeLimit = 20f;
    public float decayDelay = 1f;
    public float decayRate = 0.5f;
}
