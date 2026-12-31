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
    [SerializeField] private Button adButton;
    [SerializeField] private TMP_Text adLabel;

    private bool _adOffered;

    public void ShowVictory(int shipCoins, int bonus)
    {
        continueButton.gameObject.SetActive(false);
        resultText.text = $"<size=150%><color=#8BDAA0>VICTORY</color></size>\n\n" +
        $"Ships: {shipCoins}\nRun bonus: {bonus}\n<color=#FFCF77>+{shipCoins + bonus} coins</color>";
        gameObject.SetActive(true);
    }

    //offerContinue: not used yet in this run. canPay: enough coins for it
    public void ShowDefeat(int shipCoins, bool offerContinue, bool canPay, int price, Action continued)
    {
        resultText.text = $"<size=150%><color=#FF7777>DEFEAT</color></size>\n\n" +
        $"<color=#FFCF77>+{shipCoins} coins</color>";
        continueButton.gameObject.SetActive(offerContinue);
        continueButton.interactable = canPay;
        continueLabel.text = $"Continue - {price}";
        continueButton.onClick.RemoveAllListeners();
        continueButton.onClick.AddListener(() =>
        {
            gameObject.SetActive(false);
            continued();
        });
        gameObject.SetActive(true);
    }

    //Offers coins for a rewarded ad. Zero coins hides the button.
    public void OfferAd(int coins, Action earned)
    {
        _adOffered = coins > 0;
        adButton.gameObject.SetActive(_adOffered);
        adLabel.text = $"Watch ad + {coins}";
        adButton.onClick.RemoveAllListeners();
        adButton.onClick.AddListener(() => Services.Ads.ShowRewarded(() =>
        {
            // Runs only when the player earned the reward, never on the tap.
            _adOffered = false;
            adLabel.text = $"+{coins} added";
            earned();
        }));
        RefreshAdButton();
    }

    public void SetCanContinue(bool canPay) => continueButton.interactable = canPay;

    private void Update() => RefreshAdButton();

    // Off until an ad is ready, and off again while it plays.
    private void RefreshAdButton()
    {
        adButton.interactable = _adOffered && Services.Ads != null && Services.Ads.IsRewardedReady;
    }
}
