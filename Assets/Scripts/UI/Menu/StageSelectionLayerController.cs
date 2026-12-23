using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(StageMapScroll))]
public sealed class StageSelectionLayerController : MonoBehaviour
{
    [SerializeField] private CanvasGroup layerNormal, layerFocusedOnStage;
    [SerializeField] private Button startButton;
    private StageMapScroll scroll;
    public StageCoor SelectedStage { get; private set; }

    private void OnEnable()
    {
        scroll = GetComponent<StageMapScroll>();
        scroll.StageConfirmed += ShowStage;
        scroll.FocusLost += ShowNormal;
        startButton.onClick.AddListener(StartSelectedStage);
        ShowNormal();
    }

    private void OnDisable()
    {
        scroll.StageConfirmed -= ShowStage;
        scroll.FocusLost -= ShowNormal;
        startButton.onClick.RemoveListener(StartSelectedStage);
        if (SelectedStage) ShowNormal();
    }

    private void ShowStage(StageCoor stage)
    {
        SelectedStage = stage;
        startButton.interactable = stage.Stage && stage.Stage.difficultyData != null;
        layerNormal.gameObject.SetActive(false);
        layerFocusedOnStage.gameObject.SetActive(true);
    }

    private void StartSelectedStage()
    {
        if (!SelectedStage || !startButton.interactable) return;
        if (RockinRackinPrototype.LoadStage(SelectedStage.Stage))
            startButton.interactable = false;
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
