using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class LoadoutSelector : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private bool selectBall;
    [SerializeField] private TMP_Text label;
    private LoadoutManager loadout;

    private void OnEnable()
    {
        loadout ??= new LoadoutManager();
        Refresh();
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || data.dragging) return;
        if (selectBall) loadout.CycleBall();
        else loadout.CyclePlate();
        Refresh();
    }

    private void Refresh()
    {
        label.text = selectBall ? "공\n" + loadout.Ball.displayName : "접시\n" + loadout.Plate.displayName;
    }
}
