using System;
using System.Collections.Generic;

/// <summary>
/// Represents the serialized cloud progress data.
/// </summary>
[Serializable]
public class ProgressData
{
    // Current save format version.
    public const int CurrentVersion = 1;

    // Version stored with the serialized player data.
    public int version = CurrentVersion;

    // UTC timestamp of the save.
    public string savedAt;

    // Contains the player's saved progress values.
    public Dictionary<string, int> values = new();
}