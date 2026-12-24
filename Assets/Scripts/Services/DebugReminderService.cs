using System;
using System.Collections;
using UnityEngine;

// Used in the Editor: logs instead of showing notifications.
public class DebugReminderService : IReminderService
{
    public bool HasPermission => true;

    public IEnumerator RequestPermission(Action<bool> done)
    {
        Debug.Log("Reminder (local): permission asked, answering Yes");
        done?.Invoke(true);
        yield break;
    }

    public void Schedule(string title, string text, DateTime fireTime) =>
        Debug.Log($"Reminder (local): scheduled \"{title}\" for {fireTime:yyyy-MM-dd HH:mm}");

    public void CancelAll() => Debug.Log("Reminder (local): cancelled");
}