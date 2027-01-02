using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class CannonBall : MonoBehaviour
{
    private Rigidbody2D _rigidbody;
    private CannonBallPool _pool;
    private Vector2 _start;
    private float _range;
    private Team _team;
    private int _damage;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 position, Vector2 direction, Team team, int damage, float speed, float range, CannonBallPool pool)
    {
        _start = position;
        _range = range;
        _team = team;
        _damage = damage;
        _pool = pool;
        transform.position = position;
        _rigidbody.position = position;
        _rigidbody.linearVelocity = direction.normalized * speed;
    }
    private void FixedUpdate()
    {
        // has the ball flown its full range?
        if (Vector2.Distance(_start, _rigidbody.position) >= _range)
        {
            _pool.PlaySplash(_rigidbody.position);
            ReturnToPool();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // ignore other triggers, like the big encounter circle around the enemy
        if (other.isTrigger) return;

        Rigidbody2D otherBody = other.attachedRigidbody;
        if (otherBody == null) return;   // no rigidbody, nothing to do
        ShipCombatant otherCombatant = otherBody.GetComponent<ShipCombatant>();
        if (otherCombatant == null || otherCombatant.Team == _team) return;   // no combatant, nothing to do
        otherCombatant.TakeHit(_damage);
        _pool.PlayHit(_rigidbody.position);
        ReturnToPool();
    }

    private void ReturnToPool()
    {
        _rigidbody.linearVelocity = Vector2.zero;
        _pool.Return(this);
    }
}
