using System;

// The reminder rule from DECISIONS.md (2026-12-21): text, delay and awake hours.
public static class ReminderRule
{
    public const string Title = "Ships on the horizon!";
    public const string Text = "Your crew is ready, Captain. Set sail and claim your plunder.";

    static readonly TimeSpan Delay = TimeSpan.FromHours(24);
    //send it from 10:00 - 21:00 only
    const int AwakeFromHour = 10;
    const int AwakeUntilHour = 21;
    
    public static DateTime FireTime(DateTime leftAt)
    {
        var t = leftAt + Delay;
        if (t.Hour < AwakeFromHour)// too early: same day 10:00
            return t.Date.AddHours(AwakeFromHour);
        if (t.Hour >= AwakeUntilHour)
            return t.Date.AddDays(1).AddHours(AwakeFromHour);// too late: next day 10:00
        return t;
    }
   
}
