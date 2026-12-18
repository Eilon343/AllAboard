using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(ShipCombatant))]
// On every ship the compass can point to. Registers itself while enabled.
public class CompassTarget : MonoBehaviour
{
    public static readonly List<CompassTarget> All = new List<CompassTarget>();
    private ShipCombatant _combatant;
    private EncounterShip _encounter;

    public bool Matters => !_combatant.IsSunk && (_encounter == null || !_encounter.IsResolved);

    private void Awake()
    {
        _combatant = GetComponent<ShipCombatant>();
        _encounter = GetComponent<EncounterShip>();
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);
}
