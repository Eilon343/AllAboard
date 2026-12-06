using System.Threading.Tasks;

public interface IAuthService
{
    string PlayerId { get; }
    bool IsSignedIn { get; }
    Task<bool> StartAsync();
}
