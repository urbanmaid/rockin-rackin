using TMPro;
using UnityEngine;

public sealed class WaveCounterUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI waveText;
    [SerializeField] private TextMeshProUGUI waveProgressText;

    public void UpdateWave(int wave, int defeated, int total)
    {
        SetText(waveText, $"Wave {wave}");
        SetText(waveProgressText, total < 0 ? $"{defeated} / ∞" : $"{defeated} / {total}");
    }

    private static void SetText(TextMeshProUGUI text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }
}
