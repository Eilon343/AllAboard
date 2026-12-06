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

    public async Task LoadAsync()
    {
        if (!_auth.IsSignedIn) return; //offline, play with the localsave
        if (IsDirty) //the phone has chjanges the cloud never saw, the phone wins
        {
            await PushAsync();
            return;
        }

        try
        {
            var items = await UgsCloudSave.Instance.Data.Player.LoadAsync(new HashSet<string> { ProgressKey });
            if (!items.TryGetValue(ProgressKey, out var item))
            {
                IsDirty = true; //nothing in the cloud yet, upload what this phone has
                await PushAsync();
                return;
            }
            var data = item.Value.GetAs<ProgressData>();
            foreach (var pair in data.values)
            {
                if (_syncedkeys.Contains(pair.Key))
                    _local.SetInt(pair.Key, pair.Value); //cloud wins, copy to phone
            }
            Debug.Log("Cloud save loaded");

        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Cloud save: load failed, using the local save: {ex.Message}");
        }
    }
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
