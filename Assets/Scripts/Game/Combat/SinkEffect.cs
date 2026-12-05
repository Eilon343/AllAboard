using System.Collections;
using UnityEngine;

/// <summary>
/// When the ship sinks, shrinks and fades it out. The object stays in the scene,
/// because other scripts still reference it.
/// </summary>
[RequireComponent(typeof(ShipCombatant), typeof(SpriteRenderer))]
public sealed class SinkEffect : MonoBehaviour
{
    [SerializeField] private float sinkSeconds = 1.5f;
    [SerializeField] private float endScale = 0.6f; // part of the starting size

    private ShipCombatant _ship;
    private SpriteRenderer _spriteRenderer;

    private void Awake()
    {
        _ship = GetComponent<ShipCombatant>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        _ship.Sunk += OnSunk;
    }

    private void OnSunk(ShipCombatant ship)
    {
        StartCoroutine(Sink());
    }

    private IEnumerator Sink()
    {
        Vector3 startScale = transform.localScale;
        Color startColor = _spriteRenderer.color;
        float t = 0f;
        while (t < sinkSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / sinkSeconds); // 0 to 1
            transform.localScale = startScale * Mathf.Lerp(1f, endScale, k);
            Color c = startColor;
            c.a = Mathf.Lerp(1f, 0f, k);
            _spriteRenderer.color = c;
            yield return null; // next frame
        }
    }

    private void OnDestroy()
    {
        if (_ship != null) _ship.Sunk -= OnSunk;
    }
}
