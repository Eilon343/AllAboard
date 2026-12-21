using System.Collections;
using System;

// Local notifications that bring the player back. Rule: DECISIONS.md (2026-12-21).
public interface IReminderService 
{
    bool HasPermission { get; }
    IEnumerator RequestPermission(Action<bool> done); //run it with StartCoroutine
    void Schedule(string title, string text, DateTime fireTime);
    void CancelAll();
}
