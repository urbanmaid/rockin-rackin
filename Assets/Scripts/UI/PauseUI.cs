using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class PauseUI : MonoBehaviour
{
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private RectTransform settingsPanel;

    private RockinRackinPrototype game;
    [Header("Ingame Related Information")]
    [SerializeField] private LevelCounterUI levelCounter;
    [SerializeField] private WaveCounterUI waveCounter;

    [Header("Stage Info")]
    [SerializeField] private TextMeshProUGUI stageInfoTextTitle;
    [SerializeField] private TextMeshProUGUI stageInfoTextDesc;

    public void Initialize(RockinRackinPrototype owner, UnityAction resume, UnityAction restart, UnityAction returnToMenu)
    {
        // Get ingame data and UI
        game = owner;
        levelCounter = GetComponent<LevelCounterUI>();
        waveCounter = GetComponent<WaveCounterUI>();

        // Assign buttons
        continueButton.onClick.AddListener(resume);
        retryButton.onClick.AddListener(restart);
        menuButton.onClick.AddListener(returnToMenu);
        settingsButton.onClick.AddListener(ToggleSettings);

        // Turn off non-neccesaries
        settingsPanel.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        // The prefab can be enabled once during instantiation, before Initialize.
        if (game == null) return;

        game.RefreshCounters(levelCounter, waveCounter);
        RefreshStageInfo(game.CurrentStage);
    }

    private void RefreshStageInfo(StageDefiner stage)
    {
        if (stageInfoTextTitle != null)
            stageInfoTextTitle.text = stage != null ? stage.title : string.Empty;
        if (stageInfoTextDesc != null)
            stageInfoTextDesc.text = stage != null ? stage.description : string.Empty;
    }

    public bool SettingsOpen => settingsPanel.gameObject.activeSelf;

    private void ToggleSettings()
    {
        if (SettingsOpen)
        {
            CloseSettings();
            return;
        }

        SetMenuActionsEnabled(false);
        settingsPanel.gameObject.SetActive(true);
        settingsButton.Select();
    }

    public void CloseSettings()
    {
        settingsPanel.gameObject.SetActive(false);
        SetMenuActionsEnabled(true);
        settingsButton.Select();
    }

    private void SetMenuActionsEnabled(bool enabled)
    {
        continueButton.interactable = enabled;
        retryButton.interactable = enabled;
        menuButton.interactable = enabled;
    }

    public void Show()
    {
        gameObject.SetActive(true);
        continueButton.Select();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
