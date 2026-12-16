using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using System;
using UgsCloudSave = Unity.Services.CloudSave.CloudSaveService;

public class CloudSaveService : ISaveService
{
    const string DirtyKey = "save.dirty";
    const string ProgressKey = "progress";
    readonly ISaveService _local;
    readonly IAuthService _auth;
    readonly HashSet<string> _syncedkeys;

    Task _lastPush = Task.CompletedTask;
    bool _changedDuringPush; // a synced key changed while a push was on its way
    public CloudSaveService(IAuthService authService, IEnumerable<string> syncedKeys, string localPrefix = "")
    {
        _local = new PlayerPrefsSaveService(localPrefix);
        _auth = authService;
        _syncedkeys = new HashSet<string>(syncedKeys);
    }

    public bool IsDirty
    {
        get =>  _local.GetInt(DirtyKey) == 1;
        private set => _local.SetInt(DirtyKey, value ? 1 : 0);
    }
    public int GetInt(string key, int fallback = 0) => _local.GetInt(key, fallback);

    public void SetInt(string key, int value)
    {
        _local.SetInt(key, value);
        if (_syncedkeys.Contains(key))
        {
            IsDirty = true;
            _changedDuringPush = true;
        }
    }

    // True when this device now holds the signed-in player's progress, false when offline or the load failed.
    public async Task<bool> LoadAsync()
    {
        if (!_auth.IsSignedIn) return false; //offline, play with the localsave
        if (IsDirty) //the phone has chjanges the cloud never saw, the phone wins
        {
            await PushAsync();
            return true;
        }

        try
        {
            var items = await UgsCloudSave.Instance.Data.Player.LoadAsync(new HashSet<string> { ProgressKey });
            if (!items.TryGetValue(ProgressKey, out var item))
            {
                IsDirty = true; //nothing in the cloud yet, upload what this phone has
                await PushAsync();
                return true;
            }
            var data = item.Value.GetAs<ProgressData>();
            foreach (var pair in data.values)
            {
                if (_syncedkeys.Contains(pair.Key))
                    _local.SetInt(pair.Key, pair.Value); //cloud wins, copy to phone
            }
            Debug.Log("Cloud save loaded");
            return true;

        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Cloud save: load failed, using the local save: {ex.Message}");
            return false;
        }
    }

    // Each push waits for the one before it, so awaiting PushAsync also waits for a push already in flight.
    public Task PushAsync()
    {
        _lastPush = PushAfterAsync(_lastPush);
        return _lastPush;
    }
    async Task PushAfterAsync(Task previous)
    {
        await previous;  // never throws: PushOnceAsync catches its own errors
        await PushOnceAsync();
    }
    async Task PushOnceAsync() // was: public async Task PushAsync()
    {
        if (!IsDirty || !_auth.IsSignedIn) return; //nothing new or offline
        var data = new ProgressData { savedAt = DateTime.UtcNow.ToString("o") };
        foreach (var key in _syncedkeys)
        {
            data.values[key] = _local.GetInt(key);
        }
        _changedDuringPush = false;
        try
        {
            await UgsCloudSave.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { ProgressKey, data } });
            // Clear dirty only after the server confirmed it, so an app killed mid-upload pushes again next start.
            if (!_changedDuringPush) IsDirty = false;
            Debug.Log("Cloud save pushed");
        } catch (Exception ex)
        {
            Debug.LogWarning($"Cloud save: push failed, will retry: {ex.Message}"); //still dirty: try again at the next checkpoint
        }
    }

    // Empties this phone's progress before the identity changes. The cloud keeps it.
    public void ClearLocalProgress()
    {
        foreach (var key in _syncedkeys)
        {
            _local.SetInt(key, 0);
        }
        IsDirty = false;
    }
}
