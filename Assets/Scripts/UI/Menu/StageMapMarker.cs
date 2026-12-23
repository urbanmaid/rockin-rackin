using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(200)]
public sealed class StageMapMarker : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IScrollHandler
{
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text theme;
    [SerializeField] private CanvasGroup visibility;
    [SerializeField, Min(1)] private float focusScale = 1.08f;
    [SerializeField] private CanvasGroup focusVisibility;

    private RectTransform marker;
    private RectTransform layer;
    private StageCoor target;
    private StageMapScroll scroll;
    private Camera mapCamera;
    private Vector3 normalScale;

    internal void Initialize(StageCoor node, Camera camera)
    {
        target = node;
        mapCamera = camera;
        scroll = camera.GetComponentInParent<StageMapScroll>();
        marker = (RectTransform)transform;
        layer = (RectTransform)marker.parent;
        normalScale = marker.localScale;
        var stage = node.Stage;
        title.text = stage && !string.IsNullOrWhiteSpace(stage.title) ? stage.title : node.name;
        if (theme) theme.text = stage ? stage.theme : string.Empty;
        UpdatePosition();
    }

    private void LateUpdate() => UpdatePosition();

    public void OnPointerClick(PointerEventData data)
    {
        if (scroll && data.button == PointerEventData.InputButton.Left && !data.dragging)
            scroll.SelectStage(target);
    }

    public void OnBeginDrag(PointerEventData data) => data.eligibleForClick = false;

    public void OnDrag(PointerEventData data)
    {
        if (scroll && data.button == PointerEventData.InputButton.Left)
            scroll.DragMarker(data.position, data.delta);
    }

    public void OnScroll(PointerEventData data)
    {
        if (scroll) scroll.ScrollMarker(data.scrollDelta);
    }

    private void UpdatePosition()
    {
        if (!target || !target.isActiveAndEnabled || !mapCamera)
        {
            visibility.alpha = 0;
            visibility.blocksRaycasts = false;
            return;
        }

        Vector3 screen = mapCamera.WorldToScreenPoint(target.transform.position);
        if (screen.z < mapCamera.nearClipPlane ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out var point))
        {
            visibility.alpha = 0;
            visibility.blocksRaycasts = false;
            return;
        }
        marker.anchoredPosition = point;
        visibility.alpha = 1;
        visibility.blocksRaycasts = true;

        UpdateFocusStatus();
    }

    private void UpdateFocusStatus()
    {
        if(mapCamera == null) return;

        Transform origin = mapCamera.transform.parent;
        bool nearby = origin && (origin.position - target.transform.position).sqrMagnitude <= 1f;
        marker.localScale = normalScale * (nearby ? focusScale : 1f);

        if(focusVisibility)
        {
            focusVisibility.alpha = nearby ? 1 : 0;
        }
    }
}
