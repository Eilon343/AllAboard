using System;
using System.Threading.Tasks;
using UnityEngine;

public class AccountTransition : MonoBehaviour
{
    [SerializeField] CoinCounter coinCounter;
    [SerializeField] UpgradeButton upgradeButton;

    public static bool CanSignIn()
    {
        var auth = Services.Auth;
        return auth != null && auth.IsSignedIn && string.IsNullOrEmpty(auth.Username) && Services.Save.GetInt(CoinCounter.Key) == 0 && Services.Save.GetInt(UpgradeButton.LevelKey) == 0;
    }

    public async Task SignInAsync(string username, string password)
    {
        if (!CanSignIn())
            throw new InvalidOperationException("Sign in needs an empty guest.");
        Services.Save.ClearLocalProgress();// a leftover dirty flag would push the guest's zeros into this account
        await Services.Auth.SignInAsync(username, password);
        await ReloadAsync();
    }
    // Load the signed-in player's progress and show it.
    async Task ReloadAsync()
    {
        await Services.Save.LoadAsync(); // not dirty, so the cloud wins
        int level = Services.Save.GetInt(UpgradeButton.LevelKey);
        Services.PlayerHealth.SetMaxHp(Services.Config.Economy.MaxHp(level));
        Services.PlayerHealth.RestoreHP();
        coinCounter.Show();
        upgradeButton.Show();
    }

    // Log out only a registered player: a guest has no way back in.
    public static bool CanLogOut()
    {
        var auth = Services.Auth;
        return auth != null && auth.IsSignedIn && !string.IsNullOrEmpty(auth.Username);
    }

    // Returns false when refused: the progress could not reach the cloud, so nothing is cleared.
    public async Task<bool> LogOutAsync()
    {
        if (!CanLogOut()) return false;

        await Services.Save.PushAsync();           // also waits for a push already in flight
        if (Services.Save.IsDirty) return false;   // offline or the push failed: keep everything

        Services.Save.ClearLocalProgress();
        Services.Auth.SignOut();                   // clears the session: the next guest is a new player
        await Services.Auth.SignInAsGuestAsync();  // offline: the game goes on with an empty phone
        await ReloadAsync();
        return true;
    }
}
