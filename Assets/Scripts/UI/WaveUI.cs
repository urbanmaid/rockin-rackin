using System;
using System.Collections;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class WaveUI : MonoBehaviour
{
    public static WaveUI instance;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI textWave;
    private float opacity = 0;
    [SerializeField] private float duration = 2.5f;
    [SerializeField] private float durationTransition = 0.5f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnEnable()
    {
        instance = this;
    }

    void Start()
    {
        canvasGroup.alpha = 0;
    }

    // Update is called once per frame
    public void UpdateWave(int i)
    {
        StartCoroutine(UpdateWaveCo(i));
    }

    IEnumerator UpdateWaveCo(int i)
    {
        if (canvasGroup == null || textWave == null)
            yield break;

        textWave.text = "Wave " + i;
        // Show
        yield return StartCoroutine(ChangeOpacity(true));
        // Wait
        yield return new WaitForSecondsRealtime(duration);
        // Hide
        yield return StartCoroutine(ChangeOpacity(false));
    }

    IEnumerator ChangeOpacity(bool forAppearance)
    {
        // Set Target Opac
        float targetOpacity = forAppearance ? 1f : 0f;

        // Change with incremental move
        while (opacity != targetOpacity)
        {
            opacity = Mathf.MoveTowards(
                opacity,
                targetOpacity,
                Time.unscaledDeltaTime / durationTransition
            );

            canvasGroup.alpha = opacity;

            yield return null;
        }
    }
}
