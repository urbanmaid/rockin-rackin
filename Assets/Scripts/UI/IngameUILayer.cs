using System.Collections.Generic;
using UnityEngine;

public class IngameUILayer : MonoBehaviour
{
    private readonly List<(CanvasGroup group, float alpha, bool interactable, bool blocksRaycasts)> saved = new();
    private bool hidden;

    public void Hide()
    {
        if (hidden) return;
        hidden = true;

        // HP and Time have independent canvases without a CanvasGroup.
        foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true))
        {
            if (canvas.isRootCanvas && !canvas.TryGetComponent<CanvasGroup>(out _))
                canvas.gameObject.AddComponent<CanvasGroup>();
        }

        foreach (CanvasGroup group in GetComponentsInChildren<CanvasGroup>(true))
        {
            saved.Add((group, group.alpha, group.interactable, group.blocksRaycasts));
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
    }

    public void Restore()
    {
        if (!hidden) return;
        foreach (var state in saved)
        {
            if (state.group == null) continue;
            state.group.alpha = state.alpha;
            state.group.interactable = state.interactable;
            state.group.blocksRaycasts = state.blocksRaycasts;
        }
        saved.Clear();
        hidden = false;
    }
}
