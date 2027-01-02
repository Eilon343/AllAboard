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
    [SerializeField] private ParticleSystem burst;
    [SerializeField] private float spinDegrees = 40f;
    [SerializeField] private AudioSource sinkSound;

    private ShipCombatant _ship;
    private SpriteRenderer _spriteRenderer;

    //remember the ship to spawn it again
    private Vector3 _startScale;
    private Color _startColor;
    private Coroutine _sink;

    private void Awake()
    {
        _ship = GetComponent<ShipCombatant>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _startScale = transform.localScale;
        _startColor = _spriteRenderer.color;
    }

    private void Start()
    {
        _ship.Sunk += OnSunk;
        _ship.Revived += OnRevived;
    }

    private void OnSunk(ShipCombatant ship)
    {
        burst.Play();
        sinkSound.Play();
        _ship.Body.angularVelocity = spinDegrees;
        _sink = StartCoroutine(Sink());
    }

    private void OnRevived(ShipCombatant ship)
    {
        if (_sink != null) StopCoroutine(_sink);
        _sink = null;
        _ship.Body.angularVelocity = 0f;
        transform.localScale = _startScale;
        _spriteRenderer.color = _startColor;
    }

    private IEnumerator Sink()
    {
        Vector3 startScale = _startScale;
        Color startColor = _startColor;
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
        if (_ship != null)
        {
            _ship.Sunk -= OnSunk;
            _ship.Revived -= OnRevived;
        }
    }
}
