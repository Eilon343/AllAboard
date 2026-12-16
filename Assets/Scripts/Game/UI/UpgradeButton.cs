using TMPro;
using UnityEngine;

public class UpgradeButton : MonoBehaviour
{
    public const string LevelKey = "upgrade.hp";
    const string UpgradeId = "hp";   // upgrade_id in analytics
    [SerializeField] TMP_Text label;
    [SerializeField] CoinCounter coins;
    [SerializeField] HpDisplay hp; // optional: refreshed after each purchase
    EconomyConfig Economy => Services.Config.Economy;
    int Level => Services.Save.GetInt(LevelKey);
    int Cost => Economy.UpgradeCost(Level);
    bool IsMax => Level >= Economy.upgradeMaxLevel;
    void Start() => Show();

    public void Buy()
    {
        if (IsMax || coins.Coins < Cost) return;
        int price = Cost;   // before the level changes: the cost depends on it
        coins.Add(-price);
        Services.Save.SetInt(LevelKey, Level + 1);
        _ = Services.Save.PushAsync();
        // Apply the purchased hull upgrade.
        Services.PlayerHealth.SetMaxHp(Economy.MaxHp(Level));
        Services.Analytics?.UpgradeBought(UpgradeId, Level, price, coins.Coins);
        Show();
        //if (hp != null) hp.Show();
    }

    public void Show() => label.text = IsMax ? "HP max" : $"HP {Level + 1}: {Cost}";
}