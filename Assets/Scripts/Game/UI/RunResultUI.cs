using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

/// <summary>
/// The end of a run: victory, or defeat with one chance to continue.
/// </summary>
public class RunResultUI : MonoBehaviour
{
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueLabel;

    public void ShowVictory(int shipCoins, int bonus, Action endless)
    {
        resultText.text = $"<size=150%><color=#8BDAA0>VICTORY</color></size>\n\n" +
        $"Ships: {shipCoins}\nRun bonus: {bonus}\n<color=#FFCF77>+{shipCoins + bonus} coins</color>";
        continueButton.gameObject.SetActive(true);
        SetButton("Endless", true, endless);
        gameObject.SetActive(true);
    }

    //offerContinue: not used yet in this run. canPay: enough coins for it
    public void ShowDefeat(int shipCoins, bool offerContinue, bool canPay, int price, Action continued)
    {
        resultText.text = $"<size=150%><color=#FF7777>DEFEAT</color></size>\n\n" +
        $"<color=#FFCF77>+{shipCoins} coins</color>";
        continueButton.gameObject.SetActive(offerContinue);
        SetButton($"Continue - {price}", canPay, continued);
        gameObject.SetActive(true);
    }

    private void SetButton(string text, bool canPress, Action pressed)
    {
        continueLabel.text = text;
        continueButton.interactable = canPress;
        continueButton.onClick.RemoveAllListeners();
        continueButton.onClick.AddListener(() =>
        {
            gameObject.SetActive(false);
            pressed();
        });
    }
}
