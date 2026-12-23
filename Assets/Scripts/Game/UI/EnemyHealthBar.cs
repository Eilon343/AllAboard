using UnityEngine;
using UnityEngine.UI;

public sealed class EnemyHealthBar : MonoBehaviour
{
    [SerializeField] private ShipCombatant ship;
    [SerializeField] private Image fill;
    [SerializeField] private float heightAbove = 1.5f;

    private void Start()
    {
        ship.Health.Changed += Show;
        ship.Sunk += OnSunk;
        ship.Revived += OnRevived;
        Show();
    }


    private void OnSunk(ShipCombatant obj)
    {
        gameObject.SetActive(false);
    }
    private void OnRevived(ShipCombatant obj)
    {
        gameObject.SetActive(true);
        Show();
    }

    private void Show()
    {
        fill.fillAmount = ship.Health.NormalizedHP;
    }

    private void LateUpdate()
    {
        transform.position = ship.transform.position + Vector3.up * heightAbove;
        transform.rotation = Quaternion.identity;   // stay upright while the ship turns
    }

    private void OnDestroy()
    {
        if (ship != null && ship.Health != null)
        {
            ship.Health.Changed -= Show;
            ship.Sunk -= OnSunk;
            ship.Revived -= OnRevived;
        }
    }
}
