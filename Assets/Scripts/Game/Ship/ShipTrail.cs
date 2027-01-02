using UnityEngine;


/// <summary>
/// The trail behind a ship. Stops when the ship sinks and starts clean when it comes back,
/// so a pooled enemy never draws a line from its old place to the new one.
/// </summary>
[RequireComponent(typeof(TrailRenderer))]
public class ShipTrail : MonoBehaviour
{
    TrailRenderer _trail;
    ShipCombatant _ship;

    private void Awake()
    {
        _trail = GetComponent<TrailRenderer>();
        _ship = GetComponentInParent<ShipCombatant>();
        _ship.Sunk += OnSunk;
        _ship.Revived += OnRevived;
    }

    private void OnSunk(ShipCombatant ship) => _trail.emitting = false;
    private void OnRevived(ShipCombatant ship)
    {
        _trail.Clear(); //forget the old place
        _trail.emitting = true; 
    }

    private void OnDestroy()
    {
        if (_ship == null) return;
        _ship.Sunk -= OnSunk;
        _ship.Revived -= OnRevived;
    }
}
