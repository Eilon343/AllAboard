using System.Threading.Tasks;

/// <summary>
/// Defines the contract for player authentication.
/// </summary>
public interface IAuthService
{
    string PlayerId { get; }
    bool IsSignedIn { get; }

    Task<bool> StartAsync();

    // Links credentials to the current guest account.
    Task SignUpAsync(string username, string password);

    // Signs in to an existing account.
    Task SignInAsync(string username, string password);
    
    string Username { get; }

    Task RefreshPlayerInfoAsync();
}