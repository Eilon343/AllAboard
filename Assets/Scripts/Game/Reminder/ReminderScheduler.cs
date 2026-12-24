using System;
using UnityEngine;


// Schedules one reminder when the player leaves and cancels it when they come back.
public class ReminderScheduler : MonoBehaviour
{
    private void Start()
    {
        Services.Reminders?.CancelAll();  // the game just opened: nothing should wait
    }

    private void OnApplicationPause(bool pause)
    {
        if (Services.Reminders == null || Services.Save == null) return;
        if (!pause)
        {
            Services.Reminders.CancelAll(); //the player came back
            return;
        }
        if (Services.Save.GetInt(ReminderPromptUI.OnKey) != 1)
            return; //said no, or android said no
        if (!Services.Reminders.HasPermission) return; //turned off later in phone settings
        Services.Reminders.Schedule(ReminderRule.Title, ReminderRule.Text, ReminderRule.FireTime(DateTime.Now));
    }
}
