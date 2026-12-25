// One method per event in EVENTS.md. Screens call these; nobody else calls the Analytics SDK.
public interface IAnalyticsService
{
    void LevelStarted(int upgradeLevel, int coins);
    void EncounterStarted(int timeSec);
    void EncounterCompleted(bool won, int timeSec, int playerHpLeft, int upgradeLevel);
    void CoinsEarned(int amount, string source);
    void UpgradeBought(string upgradeId, int newLevel, int price, int coinsLeft);
    void LevelQuit(int timeSec, bool hadEncounter);
    void ConfigAssigned(string assignmentId, int coinsPerLevel);
    void Flush();   // upload what is waiting now, instead of at the next automatic upload
    void RunEnded(bool won, int wave, int timeSec, bool continueUsed);
}
