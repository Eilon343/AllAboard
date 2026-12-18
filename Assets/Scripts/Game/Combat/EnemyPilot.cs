
using UnityEngine;

public sealed class EnemyPilot : SteeringSource
{
    [SerializeField] private float preferredDistance = 6f;
    [SerializeField] private float passiveSteering = 0.15f; //slow circle when not hunting

    public ShipCombatant Target { get; set; }
    public bool Hunting { get; set; }
    public EnemyManoevure Current { get; private set; }

    private float _steering;
    public override float Steering => _steering;

    private const int ManoevureCount = 3;
    private bool _started; //his this fight picked a manoevure yet?
    private float _manoevureTimer; //seconds left in the current manoevure
    private float _orbitDistance;  // picked when a manoeuvre starts
    private bool _turnedBack;     // Pull back: reached its distance, now coming back in
    private void Update()
    {
        //not hunting, circling
        if (!Hunting || Target == null || Target.IsSunk)
        {
            _started = false;
            _steering = passiveSteering;
            return;
        }

        CombatConfig combat = Services.Config.Combat;
        _manoevureTimer -= Time.deltaTime;
        if (!_started || _manoevureTimer < 0f)
            PickManoevure(combat);
        Vector2 toTarget = Target.Body.position - (Vector2)transform.position;
        float distance = toTarget.magnitude;
        if (distance < 0.01f) return; //on top of each other, keep the last steering

        Vector2 desired;
        switch (Current)
        {
            case EnemyManoevure.Cross:
                //aim for a point ahead of the players bow, so they sail across it
                Vector2 ahead = Target.Body.position + (Vector2)Target.transform.up * combat.orbitMinDistance;
                desired = ahead - (Vector2)transform.position;
                break;
            case EnemyManoevure.PullBack:
                if (distance >= combat.pullBackDistance)
                    _turnedBack = true;
                desired = _turnedBack ? Orbit(toTarget, distance, combat.orbitMaxDistance) : -toTarget;
                break;
            default: // Orbit
                desired = Orbit(toTarget, distance, _orbitDistance);
                break;
        }
        SteerTowards(desired);
    }

    private void PickManoevure(CombatConfig combat)
    {
          // first pick: any. After that: one of the other two, never the same twice in a row
        Current = _started ? (EnemyManoevure)(((int)Current + Random.Range(1, ManoevureCount)) % ManoevureCount) : (EnemyManoevure)Random.Range(0, ManoevureCount);
        _started = true;
        _manoevureTimer = Random.Range(combat.manoeuvreMinSeconds, combat.manoeuvreMaxSeconds);
        _orbitDistance = Random.Range(combat.orbitMinDistance, combat.orbitMaxDistance);
        _turnedBack = false;
    }
    // sail around the target, keeping it on the side it's already on
    private Vector2 Orbit(Vector2 toTarget, float distance, float prefferedDistance)
    {
        Vector2 dir = toTarget / distance;
        bool targetOnLeft = Vector2.SignedAngle(transform.up, toTarget) > 0f;
        Vector2 tengent = targetOnLeft ? new Vector2(dir.y, -dir.x) : new Vector2(-dir.y, dir.x);
        // + when too far (pull in), - when too close (push out)
        float distanceError = (distance - prefferedDistance) / prefferedDistance;
        return tengent + dir * Mathf.Clamp(distanceError * 2f, -2f, 2f);
    }

    //flip the sign: positive Steering turns right.
    private void SteerTowards(Vector2 desired)
    {
        float angle = Vector2.SignedAngle(transform.up, desired);
        _steering = Mathf.Clamp(-angle / 45f, -1f, 1f);
    }
}
