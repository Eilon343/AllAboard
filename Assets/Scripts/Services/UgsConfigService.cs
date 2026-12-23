using System;
using System.Threading.Tasks;
using Unity.Services.RemoteConfig;
using UnityEngine;
using Object = UnityEngine.Object;

// UgsConfigService.cs: economy values from UGS Remote Config, with the ScriptableObject assets as defaults.
// The assets are never changed: remote values go into a runtime copy of EconomyConfig.
public class UgsConfigService : IConfigService
{
    // Remote Config keys, published in the UGS dashboard (development environment).
    public const string CoinsPerLevelKey = "coins_per_level";
    public const string UpgradeBaseCostKey = "upgrade_base_cost";
    public const string PlunderRewardKey = "plunder_reward";

    // A slow network must never hold Bootstrap for long. The SDK's own request timeout is 10 s.
    const int TimeoutMs = 3000;

    // Sanity limits: a value outside them is treated as a dashboard mistake and nothing is applied.
    const int MaxReward = 1000;
    const int MaxUpgradeBaseCost = 100000;

    public const string LocalSource = "Local SO";
    public const string RemoteSource = "Remote";

    public EconomyConfig Economy { get; private set; }
    public CombatConfig Combat { get; }
    public RunConfig Run { get; }
    public string Source { get; private set; } = LocalSource;
    public string AssignmentId { get; private set; }   // Remote Config assignment; null unless Source is Remote

    readonly EconomyConfig _defaults;

    // No targeting yet, so both attribute structs are empty.
    struct UserAttributes { }
    struct AppAttributes { }

    public UgsConfigService(EconomyConfig economyDefaults, CombatConfig combatConfig, RunConfig run)
    {
        _defaults = economyDefaults;
        Economy = economyDefaults;   // the local defaults work offline from the first frame
        Combat = combatConfig;
        Run = run;
    }

    // Called once by Bootstrap, after sign-in. On any failure the local defaults stay in place.
    public async Task FetchAsync(bool signedIn)
    {
        if (!signedIn)
        {
            Debug.Log("Config: not signed in, using local defaults");
            return;
        }
        if (_defaults == null) return;   // Bootstrap already logs a missing EconomyConfig

        Task<RuntimeConfig> fetch;
        try
        {
            fetch = RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Config: Remote Config unavailable, using local defaults: {ex.GetType().Name}");
            return;
        }

        if (await Task.WhenAny(fetch, Task.Delay(TimeoutMs)) != fetch)
        {
            // We return now and never look at this request again, so a late result is not applied.
            _ = fetch.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);   // observe a late error
            Debug.LogWarning($"Config: Remote Config timed out after {TimeoutMs} ms, using local defaults");
            return;
        }

        RuntimeConfig config;
        try
        {
            config = await fetch;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Config: Remote Config fetch failed, using local defaults: {ex.GetType().Name}");
            return;
        }

        // On a network error the SDK returns Cached or Default instead of throwing.
        // We only accept values fetched now, never values cached from an earlier run.
        if (config == null || config.origin != ConfigOrigin.Remote)
        {
            Debug.LogWarning($"Config: no fresh Remote Config (origin {config?.origin}), using local defaults");
            return;
        }

        // All three values must be valid, or none is applied.
        int? Read(string key) => config.HasKey(key) ? config.GetInt(key, int.MinValue) : (int?)null;   // the SDK returns the default for a non-integer
        if (!TryCreateRuntimeCopy(_defaults, Read(CoinsPerLevelKey), Read(UpgradeBaseCostKey), Read(PlunderRewardKey),
                out var runtime))
            return;

        Economy = runtime;
        Source = RemoteSource;
        AssignmentId = config.assignmentId;
        Debug.Log($"Config: Remote ({CoinsPerLevelKey}={runtime.coinsPerLevel}, " +
                  $"{UpgradeBaseCostKey}={runtime.upgradeBaseCost}, {PlunderRewardKey}={runtime.plunderReward})");
    }

    // Validates the three remote values and applies them to a copy of the defaults: all three or none.
    // The defaults asset is never changed. No network, so the edit-mode tests can check it.
    public static bool TryCreateRuntimeCopy(EconomyConfig defaults, int? coinsPerLevel, int? upgradeBaseCost,
        int? plunderReward, out EconomyConfig runtime)
    {
        runtime = null;
        if (defaults == null) return false;
        if (!IsValid(CoinsPerLevelKey, coinsPerLevel, 0, MaxReward) ||
            !IsValid(UpgradeBaseCostKey, upgradeBaseCost, 1, MaxUpgradeBaseCost) ||
            !IsValid(PlunderRewardKey, plunderReward, 0, MaxReward))
            return false;

        runtime = Object.Instantiate(defaults);   // a copy: the asset on disk is untouched
        runtime.name = $"{defaults.name} (Remote)";
        runtime.coinsPerLevel = coinsPerLevel.Value;
        runtime.upgradeBaseCost = upgradeBaseCost.Value;
        runtime.plunderReward = plunderReward.Value;
        return true;
    }

    static bool IsValid(string key, int? value, int min, int max)
    {
        if (value.HasValue && value.Value >= min && value.Value <= max)
            return true;

        Debug.LogWarning($"Config: {key} is missing or outside {min}-{max}, using local defaults");
        return false;
    }
}
