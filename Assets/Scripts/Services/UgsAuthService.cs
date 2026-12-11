using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

public class UgsAuthService : IAuthService
{
    // UGS environment used during initialization.
    public const string EnvironmentName = "development";
    public string PlayerId { get; private set; }

    public bool IsSignedIn { get; private set; }

    public async Task<bool> StartAsync()
    {
        try
        {
            var options = new InitializationOptions().SetEnvironmentName(EnvironmentName);
            await UnityServices.InitializeAsync(options);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Offline: {e.Message}");
            IsSignedIn = false;
            return false;
        }
        return await SignInAsGuestAsync();
    }

    void CaptureIdentity()
    {
        var auth = AuthenticationService.Instance;
        IsSignedIn = auth.IsSignedIn;
        PlayerId = auth.IsSignedIn ? auth.PlayerId : null;
    }

    public async Task<bool> SignInAsGuestAsync()
    {
        try
        {
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Offline: {e.Message}");
            CaptureIdentity();
            return false;
        }
        CaptureIdentity();
        Debug.Log($"Player {PlayerId}");
        await TryRefreshPlayerInfoAsync();
        return true;
    }

    // The username comes from player info, failing to fetch it must not fail the sign-in.
    async Task TryRefreshPlayerInfoAsync()
    {
        try
        {
            await RefreshPlayerInfoAsync();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Player info unavailable: {ex.GetType().Name}");
        }
    }


    #region Account Authentication

    /// <summary>
    /// Links credentials to the existing player.
    /// </summary>
    public async Task SignUpAsync(
        string username,
        string password)
    {
        var auth = AuthenticationService.Instance;

        if (!auth.IsSignedIn)
        {
            throw new System.InvalidOperationException(
                "An active guest session is required.");
        }

        await auth.AddUsernamePasswordAsync(
            username,
            password);
        
        // Refresh account information after successful linking.
        try
        {
            await RefreshPlayerInfoAsync();
        }
        catch (Exception ex)
        {
            Debug.LogWarning(
                $"Player info unavailable: {ex.GetType().Name}");
        }
    }

    /// <summary>
    /// Authenticates an existing player account.
    /// Account switching requires save coordination.
    /// </summary>
    public async Task SignInAsync(string username, string password)
    {
        var auth = AuthenticationService.Instance;
        auth.SignOut();   // the empty guest; credentials kept, so a failure can return to it
        try
        {
            await auth.SignInWithUsernamePasswordAsync(username, password);
        }
        catch
        {
            await SignInAsGuestAsync();   // back to the same guest, so the game stays playable
            throw;                        // the panel shows the error
        }
        CaptureIdentity();
        await TryRefreshPlayerInfoAsync();
    }

    public void SignOut()
    {
        AuthenticationService.Instance.SignOut(clearCredentials: true);   // forget the session: the next guest is a new player
        CaptureIdentity();
    }

    #endregion

    #region Player Information

    // Returns the username associated with the current player.
    public string Username =>
        AuthenticationService.Instance.IsSignedIn
            ? AuthenticationService.Instance.PlayerInfo?.Username
            : null;

    /// <summary>
    /// Refreshes the authenticated player's information.
    /// </summary>
    public async Task RefreshPlayerInfoAsync()
    {
        if (!AuthenticationService.Instance.IsSignedIn)
            return;

        await AuthenticationService.Instance.GetPlayerInfoAsync();
    }

    #endregion
}