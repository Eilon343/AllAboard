using UnityEngine;


// Shows a damage number above this ship whenever its HP goes down.
[RequireComponent(typeof(ShipCombatant))]
public class DamageNumbers : MonoBehaviour
{
    [SerializeField] private DamageNumberPool pool;
    [SerializeField] private Color color = Color.white;
    [SerializeField] private float heightAbove = 1.2f; //feel

    private void Awake() => GetComponent<ShipCombatant>().Damaged += OnDamaged;

    private void OnDamaged(int amount)
    {
        pool.Get().Play(transform.position + Vector3.up * heightAbove, amount, color, pool);
    }
}
