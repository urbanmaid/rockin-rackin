using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(StageMapScroll))]
public sealed class StageSelectionLayerController : MonoBehaviour
{
    [SerializeField] private CanvasGroup layerNormal, layerFocusedOnStage;
    private StageMapScroll scroll;
    public StageCoor SelectedStage { get; private set; }

    private void OnEnable()
    {
        scroll = GetComponent<StageMapScroll>();
        scroll.StageConfirmed += ShowStage;
        scroll.FocusLost += ShowNormal;
        ShowNormal();
    }

    private void OnDisable()
    {
        scroll.StageConfirmed -= ShowStage;
        scroll.FocusLost -= ShowNormal;
        if (SelectedStage) ShowNormal();
    }

    private void ShowStage(StageCoor stage)
    {
        SelectedStage = stage;
        layerNormal.gameObject.SetActive(false);
        layerFocusedOnStage.gameObject.SetActive(true);
    }

    public void ShowNormal()
    {
        SelectedStage = null;
        layerFocusedOnStage.gameObject.SetActive(false);
        layerNormal.gameObject.SetActive(true);
        scroll.ClearFocus();
    }

    private void Update()
    {
        if (layerFocusedOnStage.gameObject.activeSelf &&
            (!SelectedStage || Keyboard.current?.escapeKey.wasPressedThisFrame == true))
            ShowNormal();
    }
}
