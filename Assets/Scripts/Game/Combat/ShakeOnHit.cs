using UnityEngine;


// Shakes the camera whenever this ship loses HP. Goes on the player ship only.
[RequireComponent(typeof(ShipCombatant))]
public class ShakeOnHit : MonoBehaviour
{
    [SerializeField] private ShipCameraFollow cameraFollow;
    [SerializeField] private float strength = 0.15f; //feel
    [SerializeField] private float seconds = 0.15f; //feel

    private void Awake()
    {
        GetComponent<ShipCombatant>().Damaged += OnDamaged;
    }

    private void OnDamaged(int amount) => cameraFollow.Shake(strength, seconds); 
    
}
