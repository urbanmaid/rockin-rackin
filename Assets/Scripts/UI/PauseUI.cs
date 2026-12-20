using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class PauseUI : MonoBehaviour
{
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button menuButton;

    public void Initialize(UnityAction resume, UnityAction restart, UnityAction returnToMenu)
    {
        continueButton.onClick.AddListener(resume);
        retryButton.onClick.AddListener(restart);
        menuButton.onClick.AddListener(returnToMenu);
        settingsButton.onClick.AddListener(ToggleSettings);
        settingsPanel.gameObject.SetActive(false);
        gameObject.SetActive(false);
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
}
