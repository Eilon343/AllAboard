#if UNITY_EDITOR || DEVELOPMENT_BUILD
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Debug only: sliders for tuning the vibrations on a real phone.
/// Builds its own screen in code, so no scene or prefab contains it.
/// The #if above removes the whole file from a release build.
/// </summary>
public sealed class HapticsLab : MonoBehaviour
{
    #region Settings

    // Draws above every other screen.
    private const int SortingOrder = 1000;

    private static readonly Color PanelColor = new Color(0.1f, 0.12f, 0.18f, 0.97f);
    private static readonly Color ButtonColor = new Color(0.25f, 0.32f, 0.45f, 1f);
    private static readonly Color SelectedColor = new Color(0.95f, 0.65f, 0.25f, 1f);

    // Slider positions for each moment: strength, length, pulses, gap, change.
    // Same order as HapticType. Moving a slider replaces the built-in pattern.
    private readonly int[][] _values =
    {
        new[] { 140, 60, 1, 50, 0 },
        new[] { 220, 100, 2, 50, 40 },
        new[] { 255, 180, 3, 20, -70 },
        new[] { 90, 25, 1, 50, 0 },
        new[] { 60, 15, 1, 50, 0 },
        new[] { 130, 40, 1, 50, 0 }
    };

    #endregion

    #region Private Fields

    private HapticType _moment = HapticType.PlayerHit;

    private GameObject _panel;
    private TMP_Text _status;
    private Image[] _momentButtons;

    private Slider _strength;
    private Slider _length;
    private Slider _pulses;
    private Slider _gap;
    private Slider _change;

    #endregion

    #region Unity Lifecycle

    private void Start()
    {
        BuildScreen();
        SelectMoment(HapticType.PlayerHit);
        _panel.SetActive(false);
    }

    #endregion

    #region Actions

    /// <summary>
    /// Chooses which game moment the sliders change, and shows its values.
    /// </summary>
    private void SelectMoment(HapticType moment)
    {
        _moment = moment;

        int[] values = _values[(int)moment];

        // Without notify: showing the values must not count as a change.
        _strength.SetValueWithoutNotify(values[0]);
        _length.SetValueWithoutNotify(values[1]);
        _pulses.SetValueWithoutNotify(values[2]);
        _gap.SetValueWithoutNotify(values[3]);
        _change.SetValueWithoutNotify(values[4]);

        for (int i = 0; i < _momentButtons.Length; i++)
            _momentButtons[i].color = i == (int)moment ? SelectedColor : ButtonColor;

        ShowStatus("Move a slider or press PLAY");
    }

    /// <summary>
    /// Called by every slider. The game uses the new pattern immediately, also in a fight.
    /// </summary>
    private void OnSliderChanged(float value)
    {
        int[] values = _values[(int)_moment];

        values[0] = (int)_strength.value;
        values[1] = (int)_length.value;
        values[2] = (int)_pulses.value;
        values[3] = (int)_gap.value;
        values[4] = (int)_change.value;

        HapticPattern.Tune(_moment, values[0], values[1], values[2], values[3], values[4]);

        ShowStatus("Tuned");
    }

    /// <summary>
    /// Plays the selected moment through the same service as the game.
    /// </summary>
    private void Play()
    {
        if (Services.Settings != null && !Services.Settings.VibrationOn)
        {
            ShowStatus("Vibration is OFF in Settings");
            return;
        }

        Services.Haptics?.Play(_moment);
        ShowStatus("Playing");
    }

    /// <summary>
    /// Copies the pattern as C# lines, ready for HapticPattern.cs.
    /// </summary>
    private void Copy()
    {
        HapticPattern pattern = HapticPattern.For(_moment);

        string code =
            $"// {_moment}\n" +
            $"new long[] {{ {string.Join(", ", pattern.Timings)} }},\n" +
            $"new[] {{ {string.Join(", ", pattern.Amplitudes)} }}";

        GUIUtility.systemCopyBuffer = code;
        Debug.Log("Haptics Lab:\n" + code);
        ShowStatus("Copied");
    }

    private void ResetMoment()
    {
        HapticPattern.ResetTuning(_moment);
        ShowStatus("Built-in pattern is back");
    }

    /// <summary>
    /// Shows the slider values, the exact pattern that will play and a short message.
    /// </summary>
    private void ShowStatus(string message)
    {
        HapticPattern pattern = HapticPattern.For(_moment);

        string strengthNote = Services.Haptics != null && !Services.Haptics.HasStrengthControl
            ? "\nThis phone has no strength control"
            : "";

        _status.text =
            $"Strength {_strength.value}   Length {_length.value} ms\n" +
            $"Pulses {_pulses.value}   Gap {_gap.value} ms   Change {_change.value}%\n" +
            $"Plays: {string.Join(", ", pattern.Timings)} ms\n" +
            $"at: {string.Join(", ", pattern.Amplitudes)}\n" +
            message + strengthNote;
    }

    #endregion

    #region Screen Building

    /// <summary>
    /// Creates the canvas, the small open button and the panel.
    /// </summary>
    private void BuildScreen()
    {
        var canvasObject = new GameObject("CNV_HapticsLab", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        // Same reference size as the game's own screens.
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        // Small button on the left edge, away from the HUD and the wheel.
        Image open = AddButton(canvasObject.transform, "HAPTICS", new Vector2(0f, 0f), new Vector2(200f, 90f),
            () => _panel.SetActive(!_panel.activeSelf));
        open.rectTransform.anchorMin = open.rectTransform.anchorMax = new Vector2(0f, 0.6f);
        open.rectTransform.pivot = new Vector2(0f, 0.5f);

        _panel = AddImage(canvasObject.transform, "PNL_HapticsLab", PanelColor, Vector2.zero, new Vector2(960f, 1500f)).gameObject;
        Transform panel = _panel.transform;

        _momentButtons = new[]
        {
            AddButton(panel, "HIT", new Vector2(-300f, 670f), new Vector2(280f, 100f), () => SelectMoment(HapticType.PlayerHit)),
            AddButton(panel, "ENEMY SUNK", new Vector2(0f, 670f), new Vector2(280f, 100f), () => SelectMoment(HapticType.EnemySunk)),
            AddButton(panel, "PLAYER SUNK", new Vector2(300f, 670f), new Vector2(280f, 100f), () => SelectMoment(HapticType.PlayerSunk)),
            AddButton(panel, "ENEMY HIT", new Vector2(-300f, 555f), new Vector2(280f, 100f), () => SelectMoment(HapticType.EnemyHit)),
            AddButton(panel, "WHEEL TICK", new Vector2(0f, 555f), new Vector2(280f, 100f), () => SelectMoment(HapticType.SteeringTick)),
            AddButton(panel, "WHEEL LIMIT", new Vector2(300f, 555f), new Vector2(280f, 100f), () => SelectMoment(HapticType.SteeringLimit))
        };

        _strength = AddSlider(panel, "Strength", 420f, 1, 255);
        _length = AddSlider(panel, "Length", 300f, 5, 500);
        _pulses = AddSlider(panel, "Pulses", 180f, 1, 5);
        _gap = AddSlider(panel, "Gap", 60f, 20, 300);
        _change = AddSlider(panel, "Change", -60f, -90, 90);   // left: fades out, right: builds up

        _status = AddText(panel, "TXT_Status", new Vector2(0f, -240f), new Vector2(880f, 250f), 34f);

        AddButton(panel, "PLAY", new Vector2(0f, -430f), new Vector2(880f, 130f), Play);
        AddButton(panel, "COPY", new Vector2(-300f, -590f), new Vector2(280f, 120f), Copy);
        AddButton(panel, "RESET", new Vector2(0f, -590f), new Vector2(280f, 120f), ResetMoment);
        AddButton(panel, "CLOSE", new Vector2(300f, -590f), new Vector2(280f, 120f), () => _panel.SetActive(false));
    }

    private Slider AddSlider(Transform parent, string label, float y, int min, int max)
    {
        TMP_Text text = AddText(parent, "TXT_" + label, new Vector2(-330f, y), new Vector2(220f, 80f), 40f);
        text.text = label;

        // A tall, almost transparent area makes the slider easy to grab with a thumb.
        Image area = AddImage(parent, "SLD_" + label, new Color(1f, 1f, 1f, 0.04f), new Vector2(120f, y), new Vector2(620f, 110f));
        AddImage(area.transform, "IMG_Line", ButtonColor, Vector2.zero, new Vector2(620f, 16f));

        // Slider moves the handle by its anchors, so its parent is the exact track.
        var track = new GameObject("Track", typeof(RectTransform)).GetComponent<RectTransform>();
        track.SetParent(area.transform, false);
        track.sizeDelta = new Vector2(550f, 100f);

        Image handle = AddImage(track, "IMG_Handle", SelectedColor, Vector2.zero, new Vector2(70f, 0f));

        var slider = area.gameObject.AddComponent<Slider>();
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.wholeNumbers = true;
        slider.minValue = min;
        slider.maxValue = max;
        slider.onValueChanged.AddListener(OnSliderChanged);

        return slider;
    }

    private Image AddButton(Transform parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        Image image = AddImage(parent, "BTN_" + label, ButtonColor, position, size);
        image.gameObject.AddComponent<Button>().onClick.AddListener(onClick);

        AddText(image.transform, "Text (TMP)", Vector2.zero, size, 34f).text = label;

        return image;
    }

    private Image AddImage(Transform parent, string objectName, Color color, Vector2 position, Vector2 size)
    {
        var image = new GameObject(objectName, typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;

        return image;
    }

    private TMP_Text AddText(Transform parent, string objectName, Vector2 position, Vector2 size, float fontSize)
    {
        var text = new GameObject(objectName, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return text;
    }

    #endregion
}
#endif
