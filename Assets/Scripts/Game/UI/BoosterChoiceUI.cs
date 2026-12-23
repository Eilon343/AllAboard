using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The cards between waves: shows the boosters it is given and reports the one picked.</summary>
public class BoosterChoiceUI : MonoBehaviour
{
    [SerializeField] private Button[] cards;
    [SerializeField] private TMP_Text[] labels;

    private Action<BoosterType> _picked;

    public void Show(BoosterType[] boosters, Action<BoosterType> picked)
    {
        _picked = picked;
        for (int i = 0; i < cards.Length; i++)
        {
            BoosterType booster = boosters[i];
            labels[i].text = Describe(booster);
            cards[i].onClick.RemoveAllListeners();
            cards[i].onClick.AddListener(() => Pick(booster));
        }
        gameObject.SetActive(true);
    }

    private void Pick(BoosterType booster)
    {
        if (!gameObject.activeSelf) return; //two fingers on two cards: only the first counts

        gameObject.SetActive(false);
        _picked?.Invoke(booster);
    }

    private static string Describe(BoosterType type)
    {
        RunConfig run = Services.Config.Run;
        switch(type)
        {
            case BoosterType.Repair: return $"Repair\n+{run.repairPercent * 100f:0}% HP";
            case BoosterType.Damage: return $"Damage\n+{run.damageBoost * 100f:0}%";
            case BoosterType.Reload: return $"Reload\n-{run.reloadBoost * 100f:0}% time";
            case BoosterType.Speed: return $"Speed\n+{run.speedBoost * 100f:0}%";
            default: return $"Range\n+{run.rangeBoost:0.#}";
        }
    }
}
