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
    public string PlayerId
    {  get; private set; }

    public bool IsSignedIn
    { get; private set; }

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
            return true;
        } catch (Exception e)
        {
            Debug.LogWarning($"Offline: {e.Message}");
            IsSignedIn =false;  
            return false;
        }
    }
}
