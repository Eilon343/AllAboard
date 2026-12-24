using TMPro;
using UnityEngine;

public sealed class EncounterResultUI : MonoBehaviour
{
    [SerializeField] private TMP_Text resultText;
    public void Show(string title, bool won, int stageReward, int plunderReward)
    {
        int reward = stageReward + plunderReward;

        string result = won ? "WIN" : "LOSE";

        string resultColor = won ? "#8BDAA0" : "#FF7777";

        resultText.text =
            $"{title}\n" +
            $"<size=150%><color={resultColor}><b>{result}</b></color></size>\n\n" +
            $"Stage reward: {stageReward}\n" +
            $"Plunder reward: {plunderReward}\n" +
            $"<color=#FFCF77><b>+{reward} coins</b></color>";
        gameObject.SetActive(true);
    }
}
