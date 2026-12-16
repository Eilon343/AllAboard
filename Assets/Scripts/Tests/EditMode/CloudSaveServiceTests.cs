using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

// Edit-mode tests for the local side of CloudSaveService. The player is signed out, so no UGS call is made.
// The real save keys are never used; the shared dirty flag is backed up and restored around each test.
public class CloudSaveServiceTests
{
    const string CoinsKey = "test.coins";
    const string LevelKey = "test.level";
    const string PreferenceKey = "test.preference";   // not synced, like settings.soundOn
    const string DirtyKey = "save.dirty";             // the real flag CloudSaveService uses

    static readonly string[] TestKeys = { CoinsKey, LevelKey, PreferenceKey };
    bool _hadDirty;
    int _savedDirty;

    class SignedOutAuth : IAuthService
    {
        public string PlayerId => null;
        public bool IsSignedIn => false;
        public string Username => null;
        public Task<bool> StartAsync() => Task.FromResult(false);
        public Task SignUpAsync(string username, string password) => Task.CompletedTask;
        public Task SignInAsync(string username, string password) => Task.CompletedTask;
        public Task RefreshPlayerInfoAsync() => Task.CompletedTask;
        public Task<bool> SignInAsGuestAsync() => Task.FromResult(false);
        public void SignOut() { }
    }

    CloudSaveService _save;

    [SetUp]
    public void SetUp()
    {
        _hadDirty = PlayerPrefs.HasKey(DirtyKey);
        _savedDirty = PlayerPrefs.GetInt(DirtyKey);
        foreach (var key in TestKeys) PlayerPrefs.DeleteKey(key);
        PlayerPrefs.SetInt(DirtyKey, 0);
        _save = new CloudSaveService(new SignedOutAuth(), new[] { CoinsKey, LevelKey });
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var key in TestKeys) PlayerPrefs.DeleteKey(key);
        if (_hadDirty) PlayerPrefs.SetInt(DirtyKey, _savedDirty);
        else PlayerPrefs.DeleteKey(DirtyKey);
        PlayerPrefs.Save();
    }

    // Every call here returns before its first real await, so the task is already complete.
    static T Done<T>(Task<T> task)
    {
        Assert.IsTrue(task.IsCompleted, "expected the signed-out path to complete at once");
        return task.Result;
    }

    static void Done(Task task) => Assert.IsTrue(task.IsCompleted, "expected the signed-out path to complete at once");

    [Test]
    public void SetInt_SyncedKey_MarksDirty()
    {
        _save.SetInt(CoinsKey, 20);
        Assert.AreEqual(20, _save.GetInt(CoinsKey));
        Assert.IsTrue(_save.IsDirty);
    }

    [Test]
    public void SetInt_DevicePreference_DoesNotMarkDirty()
    {
        _save.SetInt(PreferenceKey, 1);
        Assert.IsFalse(_save.IsDirty);
    }

    [Test]
    public void LoadAsync_SignedOut_ReturnsFalseAndKeepsLocalProgress()
    {
        _save.SetInt(CoinsKey, 87);
        Assert.IsFalse(Done(_save.LoadAsync()));
        Assert.AreEqual(87, _save.GetInt(CoinsKey));
    }

    [Test]
    public void PushAsync_SignedOut_KeepsDirtySoOfflineProgressIsPushedLater()
    {
        _save.SetInt(CoinsKey, 40);
        Done(_save.PushAsync());
        Assert.IsTrue(_save.IsDirty);
        Assert.AreEqual(1, PlayerPrefs.GetInt(DirtyKey), "the dirty flag must survive an app restart");
    }

    [Test]
    public void ClearLocalProgress_ResetsProgressAndKeepsDevicePreferences()
    {
        _save.SetInt(CoinsKey, 87);
        _save.SetInt(LevelKey, 2);
        _save.SetInt(PreferenceKey, 1);

        _save.ClearLocalProgress();

        Assert.AreEqual(0, _save.GetInt(CoinsKey));
        Assert.AreEqual(0, _save.GetInt(LevelKey));
        Assert.AreEqual(1, _save.GetInt(PreferenceKey));
        Assert.IsFalse(_save.IsDirty);
    }

    [Test]
    public void LocalPrefix_KeepsTheTestSaveApartFromThePlayersSave()
    {
        const string prefix = "test.isolated.";
        _save.SetInt(CoinsKey, 87);
        PlayerPrefs.SetInt(DirtyKey, 0);
        try
        {
            var isolated = new CloudSaveService(new SignedOutAuth(), new[] { CoinsKey }, prefix);
            Assert.AreEqual(0, isolated.GetInt(CoinsKey));
            isolated.SetInt(CoinsKey, 5);
            Assert.AreEqual(5, isolated.GetInt(CoinsKey));
            Assert.IsTrue(isolated.IsDirty);
            Assert.AreEqual(87, _save.GetInt(CoinsKey));
            Assert.IsFalse(_save.IsDirty);
        }
        finally
        {
            PlayerPrefs.DeleteKey(prefix + CoinsKey);
            PlayerPrefs.DeleteKey(prefix + DirtyKey);
        }
    }

    [Test]
    public void PlayerPrefsSaveService_LoadAsync_ReturnsTrue()
    {
        Assert.IsTrue(Done(new PlayerPrefsSaveService().LoadAsync()));
    }
}
