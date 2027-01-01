using TMPro;
using UnityEngine;

public class WaveLabelUI : MonoBehaviour
{
    [SerializeField] private RunManager run;
    [SerializeField] private TMP_Text label;

    private void OnEnable() => run.WaveChanged += Show;
    private void OnDisable() => run.WaveChanged -= Show;
    private void Start()
    {
        Show();
    }
    private void Show()
    {
        int wave = run.WaveIndex + 1;
        int count = Services.Config.Run.WaveCount;
        label.text = wave > count ? $"Wave {wave}" : $"Wave {wave}/{count}";
    }
}
