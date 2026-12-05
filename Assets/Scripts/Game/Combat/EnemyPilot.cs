
using UnityEngine;

public sealed class EnemyPilot : SteeringSource
{
    [SerializeField] private float preferredDistance = 6f;
    [SerializeField] private float passiveSteering = 0.15f; //slow circle when not hunting

    // TEMPORARY for this task, removed in Task 8:
    [SerializeField] private ShipCombatant startTarget;

    public ShipCombatant Target { get; set; }
    public bool Hunting { get; set; }

    private float _steering;
    public override float Steering => _steering;
    private void Start()
    {
        // TEMPORARY (Task 8 removes this): fight startTarget right away
        if (startTarget != null)
        {
            Target = startTarget;
            Hunting = true;
        }
    }
    private void Update()
    {
        //not hunting, circling
        if (!Hunting || Target == null || Target.IsSunk)
        {
            _steering = passiveSteering;
            return;
        }

        //where is the target
        Vector2 toTarget = Target.Body.position - (Vector2)transform.position;
        float distance = toTarget.magnitude;
        //where to steer to
        Vector2 dir = toTarget / distance;   // unit vector towards the target

        // sail around the target, keeping it on the side it's already on
        bool targetOnLeft = Vector2.SignedAngle(transform.up, toTarget) > 0f;
        Vector2 tangent = targetOnLeft ? new Vector2(dir.y, -dir.x)
                                       : new Vector2(-dir.y, dir.x);

        // + when too far (pull in), - when too close (push out)
        float distanceError = (distance - preferredDistance) / preferredDistance;
        Vector2 desired = tangent + dir * Mathf.Clamp(distanceError * 2f, -2f, 2f);

        //flip the sign: positive Steering turns right.
        float angle = Vector2.SignedAngle(transform.up, desired);
        _steering = Mathf.Clamp(-angle / 45f, -1f, 1f);

    }
}
