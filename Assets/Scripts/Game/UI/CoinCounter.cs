using TMPro;
using UnityEngine;

// CoinCounter.cs (Assets/Scripts/Game): on your coin text in the HUD
public class CoinCounter : MonoBehaviour
{
    public const string Key = "coins"; // key for saving coins in PlayerPrefs
    [SerializeField] TMP_Text label;         // drag your coin text here
    [SerializeField] float popScale = 1.3f; //feel
    [SerializeField] float popSeconds = 0.15f;
    public int Coins => Services.Save.GetInt(Key); // get the current coin count

    float _pop;
    int _shown;

    void Start() => Show();

    public void Add(int amount)              // a button: On Click () -> CoinCounter.Add, 10
    {
        AddHidden(amount);
        Show();
    }

    // Saves the coins now; the number on screen waits for Land.
    public void AddHidden(int amount)
    {
        Services.Save.SetInt(Key, Coins + amount);
    }

    // A flying coin arrived: count it on screen.
    public void Land(int amount)
    {
        _shown = Mathf.Min(_shown + amount, Coins);
        label.text = _shown.ToString();
        _pop = 1f;
    }
    public void Show()
    {
        _shown = Coins;
        label.text = _shown.ToString();
    }

    private void Update()
    {
        if (_pop <= 0f) return;
        _pop = Mathf.Max(0f, _pop - Time.unscaledDeltaTime / popSeconds);
        label.transform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, _pop);
    }
}
