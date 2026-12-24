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
    private void Show() => label.text = $"Wave {run.WaveIndex + 1}/{Services.Config.Run.WaveCount}";
}
