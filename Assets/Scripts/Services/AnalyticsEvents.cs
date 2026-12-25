// Event names and parameter names must match Event Manager (development) exactly. See EVENTS.md.
public static class AnalyticsEventNames
{
    public const string LevelStarted = "level_started";
    public const string EncounterStarted = "encounter_started";
    public const string EncounterCompleted = "encounter_completed";
    public const string CoinsEarned = "coins_earned";
    public const string UpgradeBought = "upgrade_bought";
    public const string LevelQuit = "level_quit";
    public const string ConfigAssigned = "config_assigned";
    public const string RunEnded = "run_ended";
}

public class LevelStartedEvent : Unity.Services.Analytics.Event
{
    public LevelStartedEvent() : base(AnalyticsEventNames.LevelStarted) { }
    public int UpgradeLevel { set => SetParameter("upgrade_level", value); }
    public int Coins { set => SetParameter("coins", value); }
}

public class EncounterStartedEvent : Unity.Services.Analytics.Event
{
    public EncounterStartedEvent() : base(AnalyticsEventNames.EncounterStarted) { }
    public int TimeSec { set => SetParameter("time_sec", value); }
}

public class EncounterCompletedEvent : Unity.Services.Analytics.Event
{
    public EncounterCompletedEvent() : base(AnalyticsEventNames.EncounterCompleted) { }
    public bool Won { set => SetParameter("won", value); }
    public int TimeSec { set => SetParameter("time_sec", value); }
    public int PlayerHpLeft { set => SetParameter("player_hp_left", value); }
    public int UpgradeLevel { set => SetParameter("upgrade_level", value); }
}

public class CoinsEarnedEvent : Unity.Services.Analytics.Event
{
    public CoinsEarnedEvent() : base(AnalyticsEventNames.CoinsEarned) { }
    public int Amount { set => SetParameter("amount", value); }
    public string Source { set => SetParameter("source", value); }
}

public class UpgradeBoughtEvent : Unity.Services.Analytics.Event
{
    public UpgradeBoughtEvent() : base(AnalyticsEventNames.UpgradeBought) { }
    public string UpgradeId { set => SetParameter("upgrade_id", value); }
    public int NewLevel { set => SetParameter("new_level", value); }
    public int Price { set => SetParameter("price", value); }
    public int CoinsLeft { set => SetParameter("coins_left", value); }
}

public class LevelQuitEvent : Unity.Services.Analytics.Event
{
    public LevelQuitEvent() : base(AnalyticsEventNames.LevelQuit) { }
    public int TimeSec { set => SetParameter("time_sec", value); }
    public bool HadEncounter { set => SetParameter("had_encounter", value); }
}

public class ConfigAssignedEvent : Unity.Services.Analytics.Event
{
    public ConfigAssignedEvent() : base(AnalyticsEventNames.ConfigAssigned) { }
    public string AssignmentId { set => SetParameter("assignment_id", value); }
    public int CoinsPerLevel { set => SetParameter("coins_per_level", value); }
}

public class RunEndedEvent : Unity.Services.Analytics.Event
{
    public RunEndedEvent() : base(AnalyticsEventNames.RunEnded) { }
    public bool Won { set => SetParameter("won", value); }
    public int Wave { set => SetParameter("wave", value); }
    public int TimeSec { set => SetParameter("time_sec", value); }
    public bool ContinueUsed { set => SetParameter("continue_used", value); }
}
