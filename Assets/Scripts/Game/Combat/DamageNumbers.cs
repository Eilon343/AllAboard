using UnityEngine;


// Shows a damage number above this ship whenever its HP goes down.
[RequireComponent(typeof(ShipCombatant))]
public class DamageNumbers : MonoBehaviour
{
    [SerializeField] private DamageNumberPool pool;
    [SerializeField] private Color color = Color.white;
    [SerializeField] private float heightAbove = 1.2f; //feel
    [SerializeField] private float sideOffset = 0.45f; //feel

    private float _side = -1f;   // -1 = left, 1 = right

    private void Awake() => GetComponent<ShipCombatant>().Damaged += OnDamaged;

    private void OnDamaged(int amount)
    {
        // The balls of one volley land almost together: left, then right, so both numbers can be read.
        Vector3 offset = new Vector3(_side * sideOffset, heightAbove, 0f);
        _side = -_side;

        pool.Get().Play(transform.position + offset, amount, color, pool);
    }
}
