// PlayerPrefsSaveService.cs: today's "how", saved on the phone
using System.Threading.Tasks;
using UnityEngine;
public class PlayerPrefsSaveService : ISaveService
{
    readonly string _prefix;   // empty for the player's own save; automated tests keep theirs apart
    public PlayerPrefsSaveService(string prefix = "") => _prefix = prefix;

    public int GetInt(string key, int fallback = 0) => PlayerPrefs.GetInt(_prefix + key, fallback);
    public void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(_prefix + key, value);
        PlayerPrefs.Save();                  // write now: the phone may close us any time
    }
    public Task<bool> LoadAsync() => Task.FromResult(true);
    public Task PushAsync() => Task.CompletedTask;
    public bool IsDirty => false;
    public void ClearLocalProgress() { }
}
