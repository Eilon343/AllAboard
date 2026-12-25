using UnityEngine;

// Used when UGS did not initialize: logs the events and never touches the SDK.
public class DebugAnalytics : IAnalyticsService
{
    public void LevelStarted(int upgradeLevel, int coins) =>
        Debug.Log($"Analytics (local): level_started upgrade_level={upgradeLevel} coins={coins}");
    public void EncounterStarted(int timeSec) =>
        Debug.Log($"Analytics (local): encounter_started time_sec={timeSec}");
    public void EncounterCompleted(bool won, int timeSec, int playerHpLeft, int upgradeLevel) =>
        Debug.Log($"Analytics (local): encounter_completed won={won} time_sec={timeSec} hp={playerHpLeft} upgrade_level={upgradeLevel}");
    public void CoinsEarned(int amount, string source) =>
        Debug.Log($"Analytics (local): coins_earned amount={amount} source={source}");
    public void UpgradeBought(string upgradeId, int newLevel, int price, int coinsLeft) =>
        Debug.Log($"Analytics (local): upgrade_bought {upgradeId} new_level={newLevel} price={price} coins_left={coinsLeft}");
    public void LevelQuit(int timeSec, bool hadEncounter) =>
        Debug.Log($"Analytics (local): level_quit time_sec={timeSec} had_encounter={hadEncounter}");
    public void ConfigAssigned(string assignmentId, int coinsPerLevel) =>
        Debug.Log($"Analytics (local): config_assigned assignment_id={assignmentId} coins_per_level={coinsPerLevel}");
    public void Flush() => Debug.Log("Analytics (local): flush, nothing to upload");
    public void RunEnded(bool won, int wave, int timeSec, bool continueUsed) =>
    Debug.Log($"Analytics (local): run_ended won={won} wave={wave} time_sec={timeSec} continue_used={continueUsed}");
}
