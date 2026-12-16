using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Tools > All Aboard > Analytics Lab: plans a batch, starts and stops it, and shows what was expected and recorded.
public sealed class AnalyticsLabWindow : EditorWindow
{
    const int MaxRuns = 100;
    static readonly LabScenario[] AllScenarios = (LabScenario[])Enum.GetValues(typeof(LabScenario));

    [SerializeField] int _count = 7;
    [SerializeField] int _seed = 1;
    [SerializeField] List<LabScenario> _selected = new(AllScenarios);
    [SerializeField] int _tab;
    [NonSerialized] bool _activated;   // asked again after a recompile and every time the window opens
    readonly HashSet<int> _open = new();
    Vector2 _scroll;

    static AnalyticsLabRunner Runner => AnalyticsLabRunner.instance;

    [MenuItem("Tools/All Aboard/Analytics Lab")]
    static void Open() => GetWindow<AnalyticsLabWindow>("Analytics Lab").minSize = new Vector2(440, 480);

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        bool idle = Runner.CurrentPhase == AnalyticsLabRunner.Phase.Idle;
        DrawSetup(idle);
        DrawProgress(idle);
        _tab = GUILayout.Toolbar(_tab, new[] { "Runs", "All events" });
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        if (_tab == 0) DrawRuns();
        else foreach (var e in Runner.Events) DrawEvent(e);
        EditorGUILayout.EndScrollView();
    }

    void DrawSetup(bool idle)
    {
        EditorGUILayout.HelpBox(
            $"Plays the real game and sends real events to '{UgsAuthService.EnvironmentName}'. They carry userID " +
            $"'{UgsAuthService.TestProfile}'. Your own account and save are not used.", MessageType.Info);

        using (new EditorGUI.DisabledScope(!idle))
        {
            _count = EditorGUILayout.IntSlider("Runs", _count, 1, MaxRuns);
            _seed = EditorGUILayout.IntField("Seed", _seed);
            EditorGUILayout.LabelField("Scenarios", EditorStyles.boldLabel);
            foreach (var scenario in AllScenarios)
            {
                bool was = _selected.Contains(scenario);
                bool now = EditorGUILayout.ToggleLeft(Nice(scenario), was);
                if (now && !was) _selected.Add(scenario);
                else if (!now && was) _selected.Remove(scenario);
            }
            _activated = EditorGUILayout.ToggleLeft("I want to send automated test events to development", _activated);
        }

        // A fixed order, so the plan depends on the seed and not on the order of the clicks.
        var selected = AllScenarios.Where(_selected.Contains).ToList();
        string blocker = Runner.Blocker(_activated, selected.Count);
        bool start = false;
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(blocker != null))
                start = GUILayout.Button("Start", GUILayout.Height(28));
            using (new EditorGUI.DisabledScope(idle))
                if (GUILayout.Button("Stop", GUILayout.Height(28))) Runner.Cancel();
            using (new EditorGUI.DisabledScope(Runner.Runs.Count == 0))
                if (GUILayout.Button("Copy report", GUILayout.Height(28))) EditorGUIUtility.systemCopyBuffer = Report();
        }
        if (idle && blocker != null) EditorGUILayout.LabelField(blocker, EditorStyles.miniLabel);
        if (start)
        {
            Runner.StartBatch(_seed, _count, selected);
            GUIUtility.ExitGUI();
        }
    }

    void DrawProgress(bool idle)
    {
        if (Runner.Runs.Count == 0) return;
        int done = Runner.Runs.Count(r => r.Status is LabStatus.Passed or LabStatus.Failed or LabStatus.Cancelled);
        var rect = EditorGUILayout.GetControlRect(false, 20);
        EditorGUI.ProgressBar(rect, (float)done / Runner.Runs.Count,
            $"{done} / {Runner.Runs.Count} runs   {Runner.Elapsed:0} s   {Runner.Stage}");
        if (!idle) EditorGUILayout.LabelField("Keep Unity in front: the game stops in the background.", EditorStyles.miniLabel);
        if (Runner.Message != "")
            EditorGUILayout.HelpBox(Runner.Message, Runner.MessageIsError ? MessageType.Error : MessageType.Info);
    }

    void DrawRuns()
    {
        foreach (var run in Runner.Runs)
        {
            string title = $"{run.Number}. {Nice(run.Scenario)}: {run.Status}";
            if (run.Status != LabStatus.Pending)
                title += $"   {run.Seconds:0.0} s   {run.Recorded.Count} of {run.Expected.Count} events";
            bool open = EditorGUILayout.Foldout(_open.Contains(run.Number), title, true);
            if (open) _open.Add(run.Number);
            else _open.Remove(run.Number);
            foreach (var error in run.Errors) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (!open) continue;

            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField($"Start: upgrade level {run.UpgradeLevel}, seeded coins {run.Coins}", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Expected", EditorStyles.boldLabel);
            if (run.Expected.Count == 0) EditorGUILayout.LabelField("no events");
            foreach (var e in run.Expected) EditorGUILayout.LabelField(e.ToString(), EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField("Recorded", EditorStyles.boldLabel);
            if (run.Recorded.Count == 0) EditorGUILayout.LabelField("no events");
            foreach (var e in run.Recorded) DrawEvent(e);
            EditorGUI.indentLevel--;
        }
    }

    static string Nice(LabScenario scenario) => ObjectNames.NicifyVariableName(scenario.ToString());

    static void DrawEvent(LabEvent e) =>
        EditorGUILayout.LabelField($"{e.At:0.0} s  {e}{(e.SentToSdk ? "" : "  [not sent]")}", EditorStyles.wordWrappedLabel);

    static string Report()
    {
        var text = new StringBuilder();
        text.AppendLine($"Analytics Lab: {Runner.Message} {Runner.Elapsed:0} s");
        foreach (var run in Runner.Runs)
        {
            text.AppendLine($"{run.Number}. {run.Scenario}: {run.Status}, {run.Seconds:0.0} s");
            foreach (var e in run.Expected) text.AppendLine($"   expected {e}");
            foreach (var e in run.Recorded) text.AppendLine($"   recorded {e}{(e.SentToSdk ? "" : " [not sent]")}");
            foreach (var error in run.Errors) text.AppendLine($"   ERROR {error}");
        }
        return text.ToString();
    }
}
