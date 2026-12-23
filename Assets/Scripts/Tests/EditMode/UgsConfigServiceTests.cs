using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Edit-mode tests for Remote Config validation and the ScriptableObject fallback. No network.
public class UgsConfigServiceTests
{
    const string EconomyAssetPath = "Assets/Config/EconomyConfig.asset";
    EconomyConfig _defaults;
    EconomyConfig _runtime;

    [SetUp]
    public void SetUp()
    {
        _defaults = ScriptableObject.CreateInstance<EconomyConfig>();
        _defaults.coinsPerLevel = 20;
        _defaults.upgradeBaseCost = 150;
        _defaults.plunderReward = 5;
    }

    [TearDown]
    public void TearDown()
    {
        if (_runtime != null) Object.DestroyImmediate(_runtime);
        Object.DestroyImmediate(_defaults);
    }

    [Test]
    public void NewService_UsesLocalDefaults()
    {
        var config = new UgsConfigService(_defaults, null, null);
        Assert.AreSame(_defaults, config.Economy);
        Assert.AreEqual(UgsConfigService.LocalSource, config.Source);
    }

    [Test]
    public void FetchAsync_SignedOut_KeepsLocalDefaults()
    {
        var config = new UgsConfigService(_defaults, null, null);
        var task = config.FetchAsync(signedIn: false);
        Assert.IsTrue(task.IsCompleted);
        Assert.AreSame(_defaults, config.Economy);
        Assert.AreEqual(UgsConfigService.LocalSource, config.Source);
    }

    [Test]
    public void ValidValues_AreAppliedToACopy_AndDefaultsStayUnchanged()
    {
        Assert.IsTrue(UgsConfigService.TryCreateRuntimeCopy(_defaults, 25, 200, 7, out _runtime));
        Assert.AreNotSame(_defaults, _runtime);
        Assert.AreEqual(25, _runtime.coinsPerLevel);
        Assert.AreEqual(200, _runtime.upgradeBaseCost);
        Assert.AreEqual(7, _runtime.plunderReward);

        Assert.AreEqual(20, _defaults.coinsPerLevel);
        Assert.AreEqual(150, _defaults.upgradeBaseCost);
        Assert.AreEqual(5, _defaults.plunderReward);
    }

    [Test]
    public void ValidValues_KeepFieldsThatAreNotRemote()
    {
        _defaults.baseHp = 100;
        _defaults.hpPerUpgrade = 10;
        Assert.IsTrue(UgsConfigService.TryCreateRuntimeCopy(_defaults, 25, 200, 7, out _runtime));
        Assert.AreEqual(100, _runtime.baseHp);
        Assert.AreEqual(10, _runtime.hpPerUpgrade);
    }

    [TestCase(null, 150, 5, TestName = "Missing coins_per_level")]
    [TestCase(20, null, 5, TestName = "Missing upgrade_base_cost")]
    [TestCase(20, 150, null, TestName = "Missing plunder_reward")]
    [TestCase(-1, 150, 5, TestName = "Negative coins_per_level")]
    [TestCase(20, 0, 5, TestName = "Free upgrade_base_cost")]
    [TestCase(20, 150, 5000, TestName = "Too large plunder_reward")]
    [TestCase(int.MinValue, 150, 5, TestName = "Non-integer coins_per_level")]
    public void InvalidValue_AppliesNothing(int? coins, int? cost, int? plunder)
    {
        Assert.IsFalse(UgsConfigService.TryCreateRuntimeCopy(_defaults, coins, cost, plunder, out _runtime));
        Assert.IsNull(_runtime);
    }

    [Test]
    public void RealEconomyAsset_IsNotModifiedByARemoteCopy()
    {
        var asset = AssetDatabase.LoadAssetAtPath<EconomyConfig>(EconomyAssetPath);
        Assert.IsNotNull(asset, $"{EconomyAssetPath} not found");
        int coins = asset.coinsPerLevel, cost = asset.upgradeBaseCost, plunder = asset.plunderReward;

        Assert.IsTrue(UgsConfigService.TryCreateRuntimeCopy(asset, coins + 5, cost + 50, plunder + 2, out _runtime));

        Assert.AreEqual(coins, asset.coinsPerLevel);
        Assert.AreEqual(cost, asset.upgradeBaseCost);
        Assert.AreEqual(plunder, asset.plunderReward);
        Assert.IsFalse(EditorUtility.IsDirty(asset), "the asset must not be marked for saving");
    }
}
