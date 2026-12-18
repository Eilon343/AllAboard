using System;
using System.Collections.Generic;
using System.Linq;

// One analytics event: what the game sent, or what the Lab expects from the game state it observed.
public sealed class LabEvent
{
    public readonly string Name;
    public readonly List<KeyValuePair<string, object>> Parameters = new();
    public float At;         // seconds since the batch started
    public bool SentToSdk;   // UgsAnalytics logged it after RecordEvent returned

    public LabEvent(string name, params (string key, object value)[] parameters)
    {
        Name = name;
        foreach (var (key, value) in parameters) Parameters.Add(new KeyValuePair<string, object>(key, value));
    }

    public override string ToString() =>
        $"{Name} ({string.Join(", ", Parameters.Select(p => $"{p.Key}={p.Value}"))})";

    // Null when they match. Seconds are read a frame or two apart, so a whole-second value may differ by one.
    public string DifferenceFrom(LabEvent expected)
    {
        if (Name != expected.Name) return $"expected {expected.Name}, got {Name}";
        if (Parameters.Count != expected.Parameters.Count) return $"{Name}: wrong number of parameters";
        foreach (var want in expected.Parameters)
        {
            object got = Parameters.FirstOrDefault(p => p.Key == want.Key).Value;
            bool same = want.Key == "time_sec" && got is int a && want.Value is int b
                ? Math.Abs(a - b) <= 1
                : Equals(got, want.Value);
            if (!same) return $"{Name}.{want.Key}: expected {want.Value}, got {got ?? "nothing"}";
        }
        return null;
    }
}
