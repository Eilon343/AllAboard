using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UnityConsent;

// Runs a batch: enters Play on the isolated test profile, plays the planned runs one by one, uploads, stops Play
// and puts everything back. It is Editor code, so none of it is in a build.
public sealed class AnalyticsLabRunner : ScriptableSingleton<AnalyticsLabRunner>
{
    public enum Phase { Idle, Entering, Running, Exiting }

    const string DevelopmentEnvironment = "development";
    const string BootstrapPath = "Assets/Scenes/Bootstrap.unity";
    const string AnalyticsUserKey = "UnityAnalyticsUserId";   // where the Analytics SDK remembers its last user
    const float EnterPlayTimeout = 30f, BootstrapTimeout = 60f, RunTimeout = 180f, UploadTimeout = 15f;
    const float UploadSeconds = 4f;
    const float MaxTick = 0.25f;   // an Editor in the background ticks rarely: one tick must not use up a timeout

    // The developer's own values: read before a batch, compared before and after every run.
    static readonly string[] MainSaveKeys = { CoinCounter.Key, UpgradeButton.LevelKey, "save.dirty", "settings.soundOn" };

    // Serialized: these must survive a domain reload when Play starts.
    [SerializeField] Phase _phase;
    [SerializeField] int _seed, _count;
    [SerializeField] List<LabScenario> _selected = new();
    [SerializeField] SceneAsset _previousStartScene;
    [SerializeField] string _previousExternalId, _previousAnalyticsUser;
    [SerializeField] string[] _mainSave;   // one per key; empty when the key does not exist

    readonly Stack<IEnumerator> _routine = new();
    LabEvent _sending;
    int _step;             // -1 Bootstrap, 0..n-1 the runs, n the upload
    int _lastFrame;
    float _timeLeft;
    double _lastTick;
    bool _cancelled;

    public Phase CurrentPhase => _phase;
    public string Stage { get; private set; } = "";
    public string Message { get; private set; } = "";   // how the batch ended
    public bool MessageIsError { get; private set; }
    public float Elapsed { get; private set; }
    public List<LabRun> Runs { get; private set; } = new();
    public List<LabEvent> Events { get; } = new();      // everything in order, including config_assigned
    LabRun Current => _step >= 0 && _step < Runs.Count ? Runs[_step] : null;

    void OnEnable()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
        if (_phase == Phase.Running)   // scripts were recompiled during Play: the routine is gone, so stop cleanly
        {
            Finish("Scripts were recompiled during the batch, so it was stopped.", true);
            LeavePlayMode();
        }
    }

    void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
    }

    // Why a batch cannot start now, or null.
    public string Blocker(bool activated, int selected)
    {
        if (_phase != Phase.Idle) return "A batch is running.";
        if (!string.Equals(UgsAuthService.EnvironmentName, DevelopmentEnvironment))
            return $"The game uses '{UgsAuthService.EnvironmentName}'. The Lab only runs in '{DevelopmentEnvironment}'.";
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Stop Play mode first.";
        if (EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed) return "Scripts are compiling or have errors.";
        if (Application.internetReachability == NetworkReachability.NotReachable) return "No network: events could not be uploaded.";
        if (selected == 0) return "Select at least one scenario.";
        if (!activated) return "Tick the activation box.";
        return null;
    }

    public void StartBatch(int seed, int count, List<LabScenario> selected)
    {
        (_seed, _count, _selected) = (seed, count, selected);
        Runs = LabRun.Plan(seed, count, selected);
        Events.Clear();
        _routine.Clear();
        (Message, MessageIsError, Elapsed, _step, _cancelled, _sending) = ("", false, 0f, -1, false, null);

        _mainSave = MainSaveKeys.Select(ReadMainSave).ToArray();
        _previousAnalyticsUser = PlayerPrefs.GetString(AnalyticsUserKey, "");
        _previousExternalId = UnityServices.ExternalUserId ?? "";
        _previousStartScene = EditorSceneManager.playModeStartScene;

        SessionState.SetBool(Bootstrap.EditorTestProfileKey, true);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapPath);
        Stage = "Entering Play mode";
        _phase = Phase.Entering;
        _timeLeft = EnterPlayTimeout;
        _lastTick = EditorApplication.timeSinceStartup;
        EditorApplication.EnterPlaymode();
    }

    // Stops at once. Events the game has already sent are real, so they are still uploaded.
    public void Cancel()
    {
        if (_cancelled || _phase is not (Phase.Entering or Phase.Running)) return;
        _cancelled = true;
        if (_phase == Phase.Entering) return;   // handled when Play has started
        EndRun(LabStatus.Cancelled);
        BeginStep(Runs.Count);
    }

    void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (_phase == Phase.Idle) return;
        switch (change)
        {
            case PlayModeStateChange.EnteredPlayMode when _phase == Phase.Entering:
                if (Runs.Count == 0) Runs = LabRun.Plan(_seed, _count, _selected);   // lost in a domain reload
                _phase = Phase.Running;
                _lastTick = EditorApplication.timeSinceStartup;
                BeginStep(_cancelled ? Runs.Count : -1);
                break;
            case PlayModeStateChange.ExitingPlayMode when _phase == Phase.Running:
                EndRun(LabStatus.Cancelled);
                if (Services.Analytics is RecordingAnalytics) Services.Analytics.Flush();
                Finish("Play mode was stopped during the batch.", true);
                break;
            case PlayModeStateChange.EnteredEditMode:
                RestoreEditor();
                break;
        }
    }

    void Tick()
    {
        if (_phase is not (Phase.Entering or Phase.Running)) return;
        double now = EditorApplication.timeSinceStartup;
        float passed = Mathf.Min((float)(now - _lastTick), MaxTick);
        _lastTick = now;
        if (EditorApplication.isPaused) return;

        Elapsed += passed;
        _timeLeft -= passed;
        if (_phase == Phase.Entering)
        {
            if (_timeLeft > 0f || EditorApplication.isPlaying) return;
            Finish("Play mode did not start.", true);
            RestoreEditor();
            return;
        }

        if (Current != null) Current.Seconds += passed;
        if (Time.frameCount == _lastFrame && _timeLeft > 0f) return;   // one step per game frame
        _lastFrame = Time.frameCount;
        try
        {
            if (_timeLeft <= 0f) throw new LabException($"timed out while: {Stage}");
            Advance();
        }
        catch (Exception ex)
        {
            OnStepFailed(ex);
            return;
        }
        if (_routine.Count == 0) OnStepDone();
    }

    void Advance()
    {
        var top = _routine.Peek();
        if (!top.MoveNext()) _routine.Pop();
        else if (top.Current is IEnumerator inner) _routine.Push(inner);
    }

    void BeginStep(int step)
    {
        _step = step;
        _routine.Clear();
        if (step < 0)
        {
            _timeLeft = BootstrapTimeout;
            _routine.Push(WaitForBootstrap());
        }
        else if (step < Runs.Count)
        {
            _timeLeft = RunTimeout;
            Current.Status = LabStatus.Running;
            _routine.Push(PlayRun(Current));
        }
        else
        {
            _timeLeft = UploadTimeout;
            _routine.Push(Upload());
        }
    }

    void OnStepDone()
    {
        if (Current != null)
        {
            Current.CompareEvents();
            EndRun(Current.Errors.Count == 0 ? LabStatus.Passed : LabStatus.Failed);
        }
        if (_step < Runs.Count) BeginStep(_step + 1);
        else EndBatch();
    }

    void OnStepFailed(Exception ex)
    {
        bool known = ex is LabException or LabIsolationException;
        string reason = known ? ex.Message : ex.ToString();
        bool stopBatch = ex is LabIsolationException || Current == null;   // never go on when the profile is in doubt
        if (Current != null) Current.Errors.Add(reason);
        EndRun(LabStatus.Failed);
        if (stopBatch)
        {
            Finish(reason, true);
            LeavePlayMode();
        }
        else BeginStep(_step + 1);   // the next run starts by going Home
    }

    void EndRun(LabStatus status)
    {
        if (Current != null && Current.Status == LabStatus.Running) Current.Status = status;
    }

    void EndBatch()
    {
        int passed = Runs.Count(r => r.Status == LabStatus.Passed), failed = Runs.Count(r => r.Status == LabStatus.Failed);
        string result = $"{passed} passed, {failed} failed, {Runs.Count - passed - failed} not finished.";
        Finish(_cancelled ? $"Cancelled. {result}" : result, failed > 0);
        LeavePlayMode();
    }

    IEnumerator WaitForBootstrap()
    {
        Stage = "Waiting for Bootstrap";
        while (SceneManager.GetActiveScene().name != "Home") yield return null;
        yield return null;
        CheckIsolation();
        Services.Analytics = new RecordingAnalytics(Services.Analytics, Record);
    }

    IEnumerator PlayRun(LabRun run)
    {
        CheckIsolation();
        yield return new LabScenarios(run, stage => Stage = stage).Play();
        CheckIsolation();
    }

    // The SDK does not report whether an upload succeeded: Event Browser is the proof.
    IEnumerator Upload()
    {
        Stage = "Uploading events";
        if (SceneManager.GetActiveScene().name != "Bootstrap") Services.Analytics.Flush();   // else: nothing was sent yet
        float until = Time.realtimeSinceStartup + UploadSeconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    // Everything that keeps a batch away from the developer's account, Cloud Save and local save.
    void CheckIsolation()
    {
        if (Services.Auth == null || !Services.Auth.IsSignedIn)
            throw new LabIsolationException("The test profile could not sign in.");
        if (AuthenticationService.Instance.Profile != UgsAuthService.TestProfile)
            throw new LabIsolationException($"Signed in to profile '{AuthenticationService.Instance.Profile}', not the test profile.");
        if (UnityServices.ExternalUserId != UgsAuthService.TestProfile)
            throw new LabIsolationException("The analytics user is not the test user.");
        if (Services.Analytics is not (UgsAnalytics or RecordingAnalytics))
            throw new LabIsolationException("Unity Analytics is not running.");
        if (EndUserConsent.GetConsentState().AnalyticsIntent != ConsentStatus.Granted)
            throw new LabIsolationException("Analytics consent is not granted.");
        if (ChangedMainSaveKey() is string key)
            throw new LabIsolationException($"Your own save changed during the batch ({key}).");
    }

    static string ReadMainSave(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key).ToString() : "";

    string ChangedMainSaveKey()
    {
        for (int i = 0; i < MainSaveKeys.Length; i++)
            if (ReadMainSave(MainSaveKeys[i]) != _mainSave[i]) return MainSaveKeys[i];
        return null;
    }

    // Called by RecordingAnalytics for every event the game sends.
    void Record(LabEvent e, Action send)
    {
        e.At = Elapsed;
        Events.Add(e);
        Current?.Recorded.Add(e);
        _sending = e;
        try { send(); }
        finally { _sending = null; }
    }

    void OnLog(string message, string stackTrace, LogType type)
    {
        if (_phase != Phase.Running) return;
        const string sent = "Analytics: ";   // UgsAnalytics logs "Analytics: <name>" once RecordEvent has returned
        if (_sending != null && message == sent + _sending.Name) _sending.SentToSdk = true;
        else if (_sending == null && message == sent + AnalyticsEventNames.ConfigAssigned && Services.Config is UgsConfigService config)
        {
            // Bootstrap sends this one before the recorder is in place.
            Events.Add(new LabEvent(AnalyticsEventNames.ConfigAssigned, ("assignment_id", config.AssignmentId ?? ""),
                ("coins_per_level", config.Economy.coinsPerLevel)) { At = Elapsed, SentToSdk = true });
        }

        bool problem = type is LogType.Error or LogType.Exception or LogType.Assert ||
                       (type == LogType.Warning && message.StartsWith(sent));
        if (problem) Current?.Errors.Add($"Console: {message}");
    }

    void Finish(string message, bool isError)
    {
        (Message, MessageIsError, Stage) = (message, isError, "");
        _routine.Clear();
        _phase = Phase.Exiting;
    }

    void LeavePlayMode()
    {
        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        else RestoreEditor();
    }

    void RestoreEditor()
    {
        _phase = Phase.Idle;
        SessionState.EraseBool(Bootstrap.EditorTestProfileKey);
        EditorSceneManager.playModeStartScene = _previousStartScene;

        // Without this the developer's next Play would count as a new analytics player.
        UnityServices.ExternalUserId = _previousExternalId == UgsAuthService.TestProfile ? "" : _previousExternalId;
        if (string.IsNullOrEmpty(_previousAnalyticsUser)) PlayerPrefs.DeleteKey(AnalyticsUserKey);
        else PlayerPrefs.SetString(AnalyticsUserKey, _previousAnalyticsUser);

        if (ChangedMainSaveKey() is string changed)
        {
            for (int i = 0; i < MainSaveKeys.Length; i++)
            {
                if (_mainSave[i] == "") PlayerPrefs.DeleteKey(MainSaveKeys[i]);
                else PlayerPrefs.SetInt(MainSaveKeys[i], int.Parse(_mainSave[i]));
            }
            (Message, MessageIsError) = ($"{Message} Your own save had changed ({changed}) and was put back.", true);
        }
        PlayerPrefs.Save();
    }
}

// The test profile is in doubt: the batch stops at once.
public sealed class LabIsolationException : Exception
{
    public LabIsolationException(string message) : base(message) { }
}
