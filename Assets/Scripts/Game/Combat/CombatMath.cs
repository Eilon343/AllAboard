using UnityEngine;

public static class CombatMath
{
    // Returns true if the target is within the arc of the ship's side, and within range.
    public static bool IsInArc(Vector2 shipPosition, Vector2 sideNormal, Vector2 targetPosition, float halfArcDegrees, float range)
    {
        // Compute the vector from the ship to the target and its distance
        Vector2 toTarget = targetPosition - shipPosition;
        float distance = toTarget.magnitude;
        if (distance > range)
            return false;

        // Compute the angle between the side normal and the vector to the target
        float angle = Vector2.Angle(sideNormal, toTarget);
        return angle <= halfArcDegrees;
    }
    // Returns the direction to assist in hitting the target, considering the target's movement and the cannonball's speed.
    public static Vector2 AssistDirection(Vector2 baseDirection, Vector2 muzzlePosition,
        Vector2 targetPosition, Vector2 targetVelocity, float ballSpeed, float maxAssistDegrees)
    {
        // foresee where the target will be when the cannonball arrives
        Vector2 toTarget = targetPosition - muzzlePosition;
        float distance = toTarget.magnitude;
        float timeToHit = distance / ballSpeed;
        Vector2 predictedTargetPosition = targetPosition + targetVelocity * timeToHit;
        // compute how much to rotate the base direction towards the predicted target position'
        Vector2 toPredictedTarget = predictedTargetPosition - muzzlePosition;
        float angle = Vector2.SignedAngle(baseDirection, toPredictedTarget);
        float clampedAngle = Mathf.Clamp(angle, -maxAssistDegrees, maxAssistDegrees);
        // rotate the base direction by the clamped angle and return the new direction
        return (Quaternion.Euler(0, 0, clampedAngle) * baseDirection).normalized;
    }
}
