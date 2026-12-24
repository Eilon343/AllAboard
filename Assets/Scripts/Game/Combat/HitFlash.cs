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
    private Color _baseColor;
    private WaitForSeconds _wait;
    private Coroutine _flash;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _baseColor = _spriteRenderer.color;
        _wait = new WaitForSeconds(flashSeconds);
        _ship = GetComponent<ShipCombatant>();
        _ship.Damaged += OnDamaged;
        _ship.Revived += OnRevived;
    }

    private void OnDamaged(int amount)
    {
        // A sinking ship is faded by SinkEffect; don't fight it.
        if (_ship.IsSunk) return;

        if (_flash != null) StopCoroutine(_flash);
        _flash = StartCoroutine(Flash());
    }
    private void OnRevived(ShipCombatant ship)
    {
        if (_flash != null) StopCoroutine(_flash);
        _flash = null;
        _spriteRenderer.color = _baseColor;
    }


    private IEnumerator Flash()
    {
        _spriteRenderer.color = flashColor;
        yield return _wait;
        _spriteRenderer.color = _baseColor;
        _flash = null;
    }
}
