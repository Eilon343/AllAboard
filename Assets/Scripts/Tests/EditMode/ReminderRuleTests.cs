using System;
using NUnit.Framework;

// The reminder rule from DECISIONS.md (2026-12-21): 24 h later, inside 10:00–21:00.
public class ReminderRuleTests
{
    [Test]
    public void Afternoon_FiresExactly24HoursLater()
    {
        var left = new DateTime(2026, 12, 21, 15, 30, 0);
        Assert.AreEqual(new DateTime(2026, 12, 22, 15, 30, 0), ReminderRule.FireTime(left));
    }

    [Test]
    public void EarlyMorning_MovesTo10()
    {
        var left = new DateTime(2026, 12, 21, 3, 0, 0);
        Assert.AreEqual(new DateTime(2026, 12, 22, 10, 0, 0), ReminderRule.FireTime(left));
    }

    [Test]
    public void LateNight_MovesToNextDay10()
    {
        var left = new DateTime(2026, 12, 21, 23, 15, 0);
        Assert.AreEqual(new DateTime(2026, 12, 23, 10, 0, 0), ReminderRule.FireTime(left));
    }

    [Test]
    public void Exactly21_IsTooLate()
    {
        var left = new DateTime(2026, 12, 21, 21, 0, 0);
        Assert.AreEqual(new DateTime(2026, 12, 23, 10, 0, 0), ReminderRule.FireTime(left));
    }

    [Test]
    public void JustBefore21_StaysThatDay()
    {
        var left = new DateTime(2026, 12, 21, 20, 59, 0);
        Assert.AreEqual(new DateTime(2026, 12, 22, 20, 59, 0), ReminderRule.FireTime(left));
    }
}
