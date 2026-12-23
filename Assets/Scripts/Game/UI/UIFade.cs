using System.Collections;
using UnityEngine;

/// <summary>Fades a whole screen's UI in or out through its CanvasGroup.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class UIFade : MonoBehaviour
{
    [SerializeField] private float seconds = 0.4f;
    [SerializeField] private bool fadeInOnStart;

    private CanvasGroup _group;

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        if (fadeInOnStart) _group.alpha = 0f;
    }

    private void Start()
    {
        if (fadeInOnStart) StartCoroutine(FadeTo(1f));
    }

    public IEnumerator FadeTo(float alpha)
    {
        _group.blocksRaycasts = alpha > 0f;   // no taps on a screen that is leaving
        while (!Mathf.Approximately(_group.alpha, alpha))
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // the frame after a load is long
            _group.alpha = Mathf.MoveTowards(_group.alpha, alpha, dt / seconds);
            yield return null;
        }
    }
}
