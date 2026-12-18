using UnityEngine;

public class BroadsideWarning : MonoBehaviour
{
    [SerializeField] Broadside broadside;
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] float blinkSpeed = 12f; //feel

    private void Update()
    {
        spriteRenderer.enabled = broadside.Warning;
        if (!broadside.Warning) return;

        Color color = spriteRenderer.color;
        color.a = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * blinkSpeed));
        spriteRenderer.color = color;
    }
}
