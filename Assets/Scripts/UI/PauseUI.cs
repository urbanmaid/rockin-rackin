using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class PauseUI : MonoBehaviour
{
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button menuButton;

    public void Initialize(UnityAction resume, UnityAction restart, UnityAction returnToMenu)
    {
        continueButton.onClick.AddListener(resume);
        retryButton.onClick.AddListener(restart);
        menuButton.onClick.AddListener(returnToMenu);
        // TODO: Connect the settings panel and return to this menu when it closes.
        settingsButton.interactable = false;
        gameObject.SetActive(false);
    }

    public void Show()
    {
        gameObject.SetActive(true);
        continueButton.Select();
    }
}
