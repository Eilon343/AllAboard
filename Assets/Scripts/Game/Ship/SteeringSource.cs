using UnityEngine;

public abstract class SteeringSource : MonoBehaviour
{
    // -1 = full left, 0 = straight, +1 = full right
    public abstract float Steering { get; }
}
