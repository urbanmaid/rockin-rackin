using TMPro;
using UnityEngine;

public class FocusedStageGoal : MonoBehaviour, IFocusedStageInfo
{
    [SerializeField] private TextMeshProUGUI waveGoalText;

    public void TransferStageInfo(StageDefiner sd)
    {
        waveGoalText.text = sd ? sd.clearWave.ToString() : string.Empty;
    }
}
