using UnityEngine;

// Home: asks "Want a reminder?" once, after the first finished level. Rule: DECISIONS.md(2026 - 12 - 21).
public class ReminderPromptUI : MonoBehaviour
{
    public const string AskedKey = "reminder.asked";//1 once the player answered
    public const string OnKey = "reminder.on";//if player approved and android allowes
    [SerializeField] GameObject popup;

    private void Start()
    {
        if (Services.Save == null || Services.Reminders == null) return;
        bool finishedOne = Services.Save.GetInt(ScreenFlow.LevelsFinishedKey) > 0;
        bool asked = Services.Save.GetInt(AskedKey) == 1;
        popup.SetActive(finishedOne && !asked);
    }

    public void Yes()
    {
        Answer();
        // Only now the Android dialog appears.

        StartCoroutine(Services.Reminders.RequestPermission(allowed => Services.Save.SetInt(OnKey, allowed ? 1 : 0)));
    }

    public void No() => Answer(); //never asked again, no reminder

    void Answer()
    {
        Services.Save.SetInt(AskedKey, 1);
        popup.SetActive(false);
    }
}
