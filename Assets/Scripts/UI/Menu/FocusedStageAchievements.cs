using TMPro;
using UnityEngine;

public sealed class FocusedStageAchievements : MonoBehaviour, IFocusedStageInfo
{
    [System.Serializable]
    private struct Row
    {
        public GameObject root;
        public TMP_Text label;
        public GameObject done;
        public GameObject pending;
    }

    [SerializeField] private Row[] rows;

    public void TransferStageInfo(StageDefiner sd)
    {
        var goals = sd ? sd.achievements : null;
        for (int i = 0; i < rows.Length; i++)
        {
            Row row = rows[i];
            var goal = goals != null && i < goals.Length ? goals[i] : null;
            bool visible = goal != null && goal.kind != AchievementKind.None;
            row.root.SetActive(visible);
            if (!visible) continue;
            row.label.enableAutoSizing = true;
            row.label.fontSizeMax = 32;
            row.label.text = goal.Label;
            bool done = sd.HasAchievement(goal);
            row.done.SetActive(done);
            row.pending.SetActive(!done);
        }
    }
}
