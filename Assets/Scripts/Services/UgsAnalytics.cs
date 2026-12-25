using System;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;

// Sends events to UGS Analytics. Analytics must never break the game, so every send is guarded.
public class UgsAnalytics : IAnalyticsService
{
    // False when UnityServices.InitializeAsync has not succeeded: use DebugAnalytics then.
    public static bool IsReady => UnityServices.State == ServicesInitializationState.Initialized;

    void Send(Unity.Services.Analytics.Event e, string name)
    {
        try
        {
            AnalyticsService.Instance.RecordEvent(e);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"Analytics: {name}");
#endif
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Analytics: {name} not sent: {ex.GetType().Name}");
        }
    }

    public void LevelStarted(int upgradeLevel, int coins) =>
        Send(new LevelStartedEvent { UpgradeLevel = upgradeLevel, Coins = coins }, AnalyticsEventNames.LevelStarted);

    public void EncounterStarted(int timeSec) =>
        Send(new EncounterStartedEvent { TimeSec = timeSec }, AnalyticsEventNames.EncounterStarted);

    public void EncounterCompleted(bool won, int timeSec, int playerHpLeft, int upgradeLevel) =>
        Send(new EncounterCompletedEvent
            { Won = won, TimeSec = timeSec, PlayerHpLeft = playerHpLeft, UpgradeLevel = upgradeLevel },
            AnalyticsEventNames.EncounterCompleted);

    public void CoinsEarned(int amount, string source) =>
        Send(new CoinsEarnedEvent { Amount = amount, Source = source }, AnalyticsEventNames.CoinsEarned);

    public void UpgradeBought(string upgradeId, int newLevel, int price, int coinsLeft) =>
        Send(new UpgradeBoughtEvent
            { UpgradeId = upgradeId, NewLevel = newLevel, Price = price, CoinsLeft = coinsLeft },
            AnalyticsEventNames.UpgradeBought);

    public void LevelQuit(int timeSec, bool hadEncounter) =>
        Send(new LevelQuitEvent { TimeSec = timeSec, HadEncounter = hadEncounter }, AnalyticsEventNames.LevelQuit);

    public void ConfigAssigned(string assignmentId, int coinsPerLevel) =>
        Send(new ConfigAssignedEvent { AssignmentId = assignmentId ?? "", CoinsPerLevel = coinsPerLevel },
            AnalyticsEventNames.ConfigAssigned);

    public void Flush()
    {
        try
        {
            AnalyticsService.Instance.Flush();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Analytics: flush failed: {ex.GetType().Name}");
        }
    }

    public void RunEnded(bool won, int wave, int timeSec, bool continueUsed) =>
    Send(new RunEndedEvent { Won = won, Wave = wave, TimeSec = timeSec, ContinueUsed = continueUsed },
        AnalyticsEventNames.RunEnded);
}
