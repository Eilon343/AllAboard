using System.Collections;
using UnityEngine;

/// <summary>
/// Tints the ship's sprite for a moment whenever its HP goes down.
/// </summary>
[RequireComponent(typeof(ShipCombatant), typeof(SpriteRenderer))]
public sealed class HitFlash : MonoBehaviour
{
    [SerializeField] private Color flashColor = Color.red;
    [SerializeField] private float flashSeconds = 0.1f; // feel, not balance

    private ShipCombatant _ship;
    private SpriteRenderer _spriteRenderer;
    private int _lastHp;
    private Color _baseColor;
    private WaitForSeconds _wait;
    private Coroutine _flash;

    private void Awake()
    {
        _ship = GetComponent<ShipCombatant>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Start, not Awake: ShipCombatant creates its Health in its own Awake.
    private void Start()
    {
        _baseColor = _spriteRenderer.color;
        _lastHp = _ship.Health.CurrentHp;
        _wait = new WaitForSeconds(flashSeconds);
        _ship.Health.Changed += OnHealthChanged;
    }

    private void OnHealthChanged()
    {
        // A sinking ship is faded by SinkEffect; don't fight it.
        if (_ship.IsSunk) return;

        if (_ship.Health.CurrentHp < _lastHp)
        {
            if (_flash != null) StopCoroutine(_flash);
            _flash = StartCoroutine(Flash());
        }

        _lastHp = _ship.Health.CurrentHp;
    }

    private IEnumerator Flash()
    {
        _spriteRenderer.color = flashColor;
        yield return _wait;
        _spriteRenderer.color = _baseColor;
        _flash = null;
    }

    private void OnDestroy()
    {
        // The player's ShipHealth lives across scenes, so always unsubscribe.
        if (_ship != null && _ship.Health != null)
            _ship.Health.Changed -= OnHealthChanged;
    }
}
