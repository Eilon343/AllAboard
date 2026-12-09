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
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"Player {AuthenticationService.Instance.PlayerId}");
            PlayerId = AuthenticationService.Instance.PlayerId;
            IsSignedIn = true;

            // Refresh Account details
            try
            {
                await RefreshPlayerInfoAsync();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning(
                    $"Player info unavailable: {ex.GetType().Name}");
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Offline: {e.Message}");
            IsSignedIn = false;
            return false;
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
    public async Task SignInAsync(
        string username,
        string password)
    {
        var auth = AuthenticationService.Instance;

        if (auth.IsSignedIn)
        {
            throw new System.InvalidOperationException(
                "Account switching is not ready yet.");
        }

        await auth.SignInWithUsernamePasswordAsync(
            username,
            password);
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