// ISaveService.cs: the contract. What, not how.
using System.Threading.Tasks;

public interface ISaveService
{
    int GetInt(string key, int fallback = 0);
    void SetInt(string key, int value);
    Task LoadAsync();
    Task PushAsync();
}
