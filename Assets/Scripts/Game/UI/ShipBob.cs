using UnityEngine;

/// <summary>Rocks the ship on Home. Settle() calms it, so it is straight when Level takes over.</summary>
public class ShipBob : MonoBehaviour
{
    [SerializeField] float bobHeight = 0.06f; //how far up/down, world units
    [SerializeField] float bobSpeed = 1f;     //how fast it goes
    [SerializeField] float tiltAngle = 3f;    //how far it rocks left/right
    [SerializeField] float tiltSpeed = 1f;    //how fast it rocks
    [SerializeField] float settleSeconds = 0.3f;

    Vector3 startPos;
    float strength = 1f;   //1 = full rocking, 0 = still
    bool settling;

    void Awake()
    {
        startPos = transform.localPosition; //remember the starting position
    }

    public void Settle() => settling = true;

    void Update()
    {
        if (settling)
            strength = Mathf.MoveTowards(strength, 0f, Time.deltaTime / settleSeconds);

        float t = Time.time;
        transform.localPosition = startPos + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight * strength);
        transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * tiltSpeed) * tiltAngle * strength);
    }
}