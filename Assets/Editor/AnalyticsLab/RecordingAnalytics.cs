using System;

// Sits between the game and the real analytics service during a Lab batch: notes each call, then passes it on.
public sealed class RecordingAnalytics : IAnalyticsService
{
    readonly IAnalyticsService _inner;
    readonly Action<LabEvent, Action> _record;

    public RecordingAnalytics(IAnalyticsService inner, Action<LabEvent, Action> record) =>
        (_inner, _record) = (inner, record);

    public void LevelStarted(int upgradeLevel, int coins) =>
        _record(new LabEvent(AnalyticsEventNames.LevelStarted, ("upgrade_level", upgradeLevel), ("coins", coins)),
            () => _inner.LevelStarted(upgradeLevel, coins));

    public void EncounterStarted(int timeSec) =>
        _record(new LabEvent(AnalyticsEventNames.EncounterStarted, ("time_sec", timeSec)),
            () => _inner.EncounterStarted(timeSec));

    public void EncounterCompleted(bool won, int timeSec, int playerHpLeft, int upgradeLevel) =>
        _record(new LabEvent(AnalyticsEventNames.EncounterCompleted, ("won", won), ("time_sec", timeSec),
                ("player_hp_left", playerHpLeft), ("upgrade_level", upgradeLevel)),
            () => _inner.EncounterCompleted(won, timeSec, playerHpLeft, upgradeLevel));

    public void CoinsEarned(int amount, string source) =>
        _record(new LabEvent(AnalyticsEventNames.CoinsEarned, ("amount", amount), ("source", source)),
            () => _inner.CoinsEarned(amount, source));

    public void UpgradeBought(string upgradeId, int newLevel, int price, int coinsLeft) =>
        _record(new LabEvent(AnalyticsEventNames.UpgradeBought, ("upgrade_id", upgradeId), ("new_level", newLevel),
                ("price", price), ("coins_left", coinsLeft)),
            () => _inner.UpgradeBought(upgradeId, newLevel, price, coinsLeft));

    public void LevelQuit(int timeSec, bool hadEncounter) =>
        _record(new LabEvent(AnalyticsEventNames.LevelQuit, ("time_sec", timeSec), ("had_encounter", hadEncounter)),
            () => _inner.LevelQuit(timeSec, hadEncounter));

    public void ConfigAssigned(string assignmentId, int coinsPerLevel) =>
        _record(new LabEvent(AnalyticsEventNames.ConfigAssigned, ("assignment_id", assignmentId),
                ("coins_per_level", coinsPerLevel)),
            () => _inner.ConfigAssigned(assignmentId, coinsPerLevel));

    public void Flush() => _inner.Flush();
    public void RunEnded(bool won, int wave, int timeSec, bool continueUsed) =>
    _record(new LabEvent(AnalyticsEventNames.RunEnded, ("won", won), ("wave", wave), ("time_sec", timeSec),
            ("continue_used", continueUsed)),
        () => _inner.RunEnded(won, wave, timeSec, continueUsed));
}
