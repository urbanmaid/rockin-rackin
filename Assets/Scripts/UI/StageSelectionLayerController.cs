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
        ShowNormal();
    }

    private void OnDisable()
    {
        scroll.StageConfirmed -= ShowStage;
        if (SelectedStage) ShowNormal();
    }

    private void ShowStage(StageCoor stage)
    {
        SelectedStage = stage;
        scroll.SetScrollingEnabled(false);
        layerNormal.gameObject.SetActive(false);
        layerFocusedOnStage.gameObject.SetActive(true);
    }

    public void ShowNormal()
    {
        SelectedStage = null;
        layerFocusedOnStage.gameObject.SetActive(false);
        layerNormal.gameObject.SetActive(true);
        scroll.SetScrollingEnabled(true);
    }

    private void Update()
    {
        if (!scroll.enabled && layerFocusedOnStage.gameObject.activeSelf &&
            (!SelectedStage || Keyboard.current?.escapeKey.wasPressedThisFrame == true))
            ShowNormal();
    }
}
