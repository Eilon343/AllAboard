using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class CloudSaveService : ISaveService
{
    const string DirtyKey = "save.dirty";
    readonly ISaveService _local = new PlayerPrefsSaveService();
    readonly IAuthService _auth;
    readonly HashSet<string> _syncedkeys;
    public CloudSaveService(IAuthService authService, IEnumerable<string> syncedKeys)
    {
        _auth = authService;
        _syncedkeys = new HashSet<string>(syncedKeys);
    }

    bool IsDirty
    {
        get =>  _local.GetInt(DirtyKey) == 1;
        set => _local.SetInt(DirtyKey, value ? 1 : 0);
    }
    public int GetInt(string key, int fallback = 0) => _local.GetInt(key, fallback);

    public void SetInt(string key, int value)
    {
        _local.SetInt(key, value);
        if (_syncedkeys.Contains(key))
        {
            IsDirty = true;
        }
    }

    public Task LoadAsync() => Task.CompletedTask;
    public Task PushAsync() => Task.CompletedTask;
}
