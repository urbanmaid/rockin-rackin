using System.Collections.Generic;
using UnityEngine;

public class RankUI : MonoBehaviour, IFocusedStageInfo
{
    // Object with this class will have vertical layout group

    public RankUIElement rankUIElement;
    public int rankUICount = 6;
    [SerializeField] private TMPro.TMP_Text header;
    private readonly List<RankUIElement> generatedElements = new();
    private string stageId = RankManager.Legacy;

    public void TransferStageInfo(StageDefiner sd)
    {
        stageId = sd ? sd.StageId : null;
        GenerateRankBoard();
    }

    public void ResetDisplayedRecords()
    {
        if (string.IsNullOrEmpty(stageId)) return;
        RankManager.ResetRecords(stageId);
        GenerateRankBoard();
    }

    public void GenerateRankBoard()
    {
        GenerateRankBoard(RankManager.LoadRecords(stageId));
    }

    public void GenerateRankBoard(List<RankElement> element)
    {
        if(element == null || rankUIElement == null)
        {
            return;
        }

        ClearGeneratedElements();
        if (header) header.text = element.Count == 0 ? "No records yet" : "Top Scores";
        if (rankUIElement.gameObject.scene.IsValid()) rankUIElement.gameObject.SetActive(false);

        int displayCount = Mathf.Min(rankUICount, element.Count);
        for(int i = 0 ; i < displayCount ; i++)
        {
            RankUIElement uiElement = Instantiate(rankUIElement, transform);
            if (stageId != RankManager.Legacy) uiElement.UseCompactLayout();
            uiElement.gameObject.SetActive(true);
            uiElement.SetRecordText(element[i]);
            generatedElements.Add(uiElement);
        }
    }

    private void ClearGeneratedElements()
    {
        for (int i = generatedElements.Count - 1; i >= 0; i--)
        {
            if (generatedElements[i] != null)
            {
                generatedElements[i].gameObject.SetActive(false);
                Destroy(generatedElements[i].gameObject);
            }
        }

        generatedElements.Clear();
    }
}
