using System;
using System.Collections;
using Unity.Notifications.Android;


// Talks to Android through the Mobile Notifications package.

public class AndroidReminderService : IReminderService
{
    const string ChannelId = "reminders";

    public AndroidReminderService()
    {
        AndroidNotificationCenter.Initialize();
        AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(ChannelId, "Reminders", "A reminder to come back to the game", Importance.Default));
    }

    public bool HasPermission => AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed;

    public IEnumerator RequestPermission(Action<bool> done)
    {
        var request = new PermissionRequest(); //show the android dialog

        while (request.Status == PermissionStatus.RequestPending)
            yield return null;
        done?.Invoke(request.Status == PermissionStatus.Allowed);
    }

    public void Schedule(string title, string text, DateTime fireTime)
    {
        CancelAll();   // never more than one reminder waiting
        AndroidNotificationCenter.SendNotification(
            new AndroidNotification(title, text, fireTime), ChannelId);
    }

    public void CancelAll() => AndroidNotificationCenter.CancelAllScheduledNotifications();
}