using System;
using System.Collections.Generic;
using System.Linq;

public enum LabScenario
{
    Victory,
    Defeat,
    QuitBeforeCombat,
    QuitDuringCombat,
    EscapeAndReengage,
    UpgradePurchase,
    InsufficientFunds
}

public enum LabStatus { Pending, Running, Passed, Failed, Cancelled }

// One planned run of the Analytics Lab, and what came out of it.
public sealed class LabRun
{
    public int Number;
    public LabScenario Scenario;
    public LabStatus Status;

    // Chosen from the seed when the batch is planned.
    public int UpgradeLevel;
    public int Coins;
    public float Delay;   // 0 to 1, scaled by each scenario

    public float Seconds;
    public readonly List<LabEvent> Expected = new();
    public readonly List<LabEvent> Recorded = new();
    public readonly List<string> Errors = new();

    // Same seed, count and selection: same plan. Every selected scenario is used before any repeats.
    public static List<LabRun> Plan(int seed, int count, IReadOnlyList<LabScenario> selected)
    {
        var random = new Random(seed);
        var runs = new List<LabRun>();
        while (runs.Count < count)
        {
            var round = selected.ToList();
            for (int i = round.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (round[i], round[j]) = (round[j], round[i]);
            }
            foreach (var scenario in round)
            {
                if (runs.Count == count) break;
                runs.Add(new LabRun
                {
                    Number = runs.Count + 1,
                    Scenario = scenario,
                    UpgradeLevel = random.Next(0, 4),
                    Coins = random.Next(0, 101),
                    Delay = (float)random.NextDouble()
                });
            }
        }
        return runs;
    }

    public void CompareEvents()
    {
        for (int i = 0; i < Math.Max(Expected.Count, Recorded.Count); i++)
        {
            if (i >= Recorded.Count) Errors.Add($"missing event: {Expected[i]}");
            else if (i >= Expected.Count) Errors.Add($"unexpected event: {Recorded[i]}");
            else if (Recorded[i].DifferenceFrom(Expected[i]) is string difference) Errors.Add(difference);
        }
        foreach (var e in Recorded)
            if (!e.SentToSdk) Errors.Add($"{e.Name} did not reach the Analytics SDK");
    }
}
