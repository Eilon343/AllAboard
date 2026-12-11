// ISaveService.cs: the contract. What, not how.
using System.Threading.Tasks;

public interface ISaveService
{
    int GetInt(string key, int fallback = 0);
    void SetInt(string key, int value);
    Task<bool> LoadAsync(); // true when this device now holds the signed-in player's progress
    Task PushAsync();
    bool IsDirty { get; } //true while the phone has progress the cloud hasnt seen
    void ClearLocalProgress(); // only after a successful push, or for a player with nothing to lose
}
