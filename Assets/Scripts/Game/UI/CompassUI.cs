using UnityEngine;

// On the Level HUD compass. Turns the needle towards the nearest CompassTarget
public class CompassUI : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private GameObject visuals; //dial, needle, cap
    [SerializeField] private RectTransform needle;
    [SerializeField] private float turnSpeed = 360f; //degress per seconde, feel

    private void Update()
    {
        CompassTarget nearest = FindNearest();
        visuals.SetActive(nearest != null);
        if (nearest == null) return;

        //the camare never rotates, so world up is screen up
        Vector2 toTarget = nearest.transform.position - player.position;
        float targetAngle = Vector2.SignedAngle(Vector2.up, toTarget);
        float angle = Mathf.MoveTowardsAngle(needle.localEulerAngles.z, targetAngle, turnSpeed * Time.deltaTime);
        needle.localEulerAngles = new Vector3(0f, 0f, angle);
    }

    private CompassTarget FindNearest()
    {
        CompassTarget best = null;
        float bestDistance = float.MaxValue;
        foreach (CompassTarget target in CompassTarget.All)
        {
            if (!target.Matters) continue;
            float d = Vector2.Distance(player.position, target.transform.position);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = target;
            }
        }
        return best;
    }
}
