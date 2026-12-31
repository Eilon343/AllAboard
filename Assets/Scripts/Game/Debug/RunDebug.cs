#if UNITY_EDITOR || DEVELOPMENT_BUILD
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Debug only: WIN and LOSE buttons that end the run, for testing the result screen.
/// Builds its own buttons in code. The #if above removes the whole file from a release build.
/// </summary>
public sealed class RunDebug : MonoBehaviour
{
    private RunManager _run;
    private Canvas _canvas;

    private void Start()
    {
        BuildButtons();
        SceneManager.sceneLoaded += OnSceneLoaded;
        FindRun();
    }

    private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindRun();

    // Only Level has a RunManager.
    private void FindRun() => _run = FindAnyObjectByType<RunManager>();

    private void Update() => _canvas.enabled = _run != null && !_run.IsRunOver;

    private void BuildButtons()
    {
        var canvasObject = new GameObject("CNV_RunDebug", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        _canvas = canvasObject.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 999;   // under the Haptics Lab panel

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        // Left edge, below the HAPTICS button.
        AddButton("WIN", 0.54f, () => _run.DebugWin());
        AddButton("LOSE", 0.48f, () => _run.DebugLose());
    }

    private void AddButton(string label, float height, UnityAction clicked)
    {
        var button = new GameObject("BTN_Debug" + label, typeof(Image), typeof(Button));
        var rect = (RectTransform)button.transform;
        rect.SetParent(_canvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, height);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(200f, 90f);
        button.GetComponent<Image>().color = new Color(0.25f, 0.32f, 0.45f, 1f);
        button.GetComponent<Button>().onClick.AddListener(clicked);

        var text = new GameObject("TXT_Label", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.sizeDelta = rect.sizeDelta;
        text.text = label;
        text.fontSize = 34f;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }
}
#endif
