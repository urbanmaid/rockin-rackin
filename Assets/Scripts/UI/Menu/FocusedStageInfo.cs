using UnityEngine;

public class FocusedStageInfo : MonoBehaviour
{
    [SerializeField] private StageSelectionLayerController selection;
    public StageCoor SelectedStage => selection ? selection.SelectedStage : null;

    private void OnEnable()
    {
        var node = SelectedStage;
        var stage = node ? node.Stage : null;
        foreach (var view in GetComponentsInChildren<IFocusedStageInfo>(true))
            view.TransferStageInfo(stage);
    }
}

public interface IFocusedStageInfo
{
    void TransferStageInfo(StageDefiner sd);
}
