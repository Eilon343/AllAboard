using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using System;
using UgsCloudSave = Unity.Services.CloudSave.CloudSaveService;

public class CloudSaveService : ISaveService
{
    const string DirtyKey = "save.dirty";
    const string ProgressKey = "progress";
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
    public async Task PushAsync()
    {
        if (!IsDirty || !_auth.IsSignedIn) return; //nothing new or offline
        var data = new ProgressData { savedAt = DateTime.UtcNow.ToString("o") };
        foreach (var key in _syncedkeys)
        {
            data.values[key] = _local.GetInt(key);
        }
        IsDirty = false; //clear before the await, a setint during the push sets it again
        try
        {
            await UgsCloudSave.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { ProgressKey, data } });
            Debug.Log("Cloud save pushed");
        } catch (Exception ex)
        {
            IsDirty = true; //failed, try again at the next checkpoint
            Debug.LogWarning($"Cloud save: push failed, will retry: {ex.Message}");
        }
    }
}
