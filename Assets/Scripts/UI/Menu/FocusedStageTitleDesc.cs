using TMPro;
using UnityEngine;

public class FocusedStageTitleDesc : MonoBehaviour, IFocusedStageInfo
{
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text theme;
    [SerializeField] private TMP_Text description;

    public void TransferStageInfo(StageDefiner sd)
    {
        var node = GetComponentInParent<FocusedStageInfo>()?.SelectedStage;
        title.text = sd && !string.IsNullOrWhiteSpace(sd.title)
            ? sd.title : node ? node.name : string.Empty;
        theme.text = sd ? sd.theme ?? string.Empty : string.Empty;
        description.text = sd ? sd.description ?? string.Empty : string.Empty;
    }
}
