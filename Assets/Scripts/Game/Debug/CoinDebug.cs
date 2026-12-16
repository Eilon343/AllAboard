#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;

// F12 adds test coins. Editor only, and Bootstrap adds it only to an economy debug session
// (Tools > All Aboard > Economy Debug), which plays on the isolated test profile.
public class CoinDebug : MonoBehaviour
{
    const int GrantCoins = 1000;   // a test value, not part of the economy

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
            Grant();
    }

    void Grant()
    {
        if (Services.Auth is not UgsAuthService { IsTestProfile: true })
        {
            Debug.LogWarning("[EconomyDebug] Refused: this is not the test profile.");
            return;
        }

        var counter = FindAnyObjectByType<CoinCounter>();   // Home and Level each have one
        if (counter == null)
        {
            Debug.LogWarning("[EconomyDebug] No coin counter on this screen, nothing added.");
            return;
        }

        int before = counter.Coins;
        counter.Add(GrantCoins);   // saves and refreshes the HUD; sends no analytics event
        Debug.Log($"[EconomyDebug] Coins: {before} -> {counter.Coins} (+{GrantCoins}, test profile)");
    }
}
#endif
