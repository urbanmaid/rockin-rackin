using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class StageMapScroll : MonoBehaviour
{
    [SerializeField] private Camera mapCamera;
    [SerializeField] private Transform map;
    [SerializeField] private Rect centerBounds = new Rect(-5, -5, 10, 10);
    [SerializeField, Min(0)] private float speed = 7f;
    [SerializeField, Min(0)] private float wheelStep = 1f;

    [Header("Focus")]
    [SerializeField, Min(1f)] private float focusSenseDistance = 2.5f;
    [SerializeField, Min(0.01f)] private float focusDuration = 0.25f;

    private StageCoor focusTarget;
    private StageCoor focusedStage;
    public event System.Action<StageCoor> StageConfirmed;
    public event System.Action FocusLost;
    private bool confirmed;
    private Vector3 focusStart;
    private float focusElapsed;

    private Pointer dragging;
    private Vector3 anchor;

    public void SetScrollingEnabled(bool allowed) => enabled = allowed;

    private void OnDisable()
    {
        dragging = null;
        ClearFocus();
    }

    public void ClearFocus()
    {
        focusTarget = null;
        focusedStage = null;
        confirmed = false;
    }

    private void CheckFocus()
    {
        if (!confirmed && !focusedStage) return;
        if (focusedStage && focusedStage.isActiveAndEnabled &&
            (transform.position - focusedStage.transform.position).sqrMagnitude <= 0.01f * 0.01f) return;
        bool notify = confirmed;
        ClearFocus();
        if (notify) FocusLost?.Invoke();
    }

    private void BeginFocus()
    {
        float nearestSquared = focusSenseDistance;
        StageCoor nearest = null;
        foreach (var stage in FindObjectsByType<StageCoor>())
        {
            if (!stage.isActiveAndEnabled || stage.gameObject.scene != gameObject.scene) continue;
            float distanceSquared = (stage.transform.position - transform.position).sqrMagnitude;
            if (distanceSquared > nearestSquared) continue;
            nearestSquared = distanceSquared;
            nearest = stage;
        }
        SelectStage(nearest);
    }

    public void SelectStage(StageCoor stage)
    {
        if (!isActiveAndEnabled || !stage || !stage.isActiveAndEnabled || stage == focusTarget) return;
        CheckFocus();
        if (stage == focusedStage)
        {
            if (confirmed) return;
            confirmed = true;
            StageConfirmed?.Invoke(stage);
            return;
        }
        if (confirmed) FocusLost?.Invoke();
        ClearFocus();
        focusStart = transform.position;
        focusTarget = stage;
        dragging = null;
        focusElapsed = 0f;
    }

    internal void DragMarker(Vector2 screen, Vector2 delta)
    {
        if (isActiveAndEnabled) Move(MapPoint(screen - delta) - MapPoint(screen));
    }

    internal void ScrollMarker(Vector2 wheel)
    {
        if (isActiveAndEnabled) Move(WheelDelta(wheel));
    }

    private Vector2 WheelDelta(Vector2 wheel)
    {
        if (Keyboard.current?.shiftKey.isPressed == true) wheel = new Vector2(wheel.y, 0);
        return Vector2.ClampMagnitude(wheel, 1f) * wheelStep;
    }

    private Vector3 MapPoint(Vector2 screen)
    {
        Ray ray = mapCamera.ScreenPointToRay(screen);
        Plane plane = new Plane(map.forward, map.position);
        plane.Raycast(ray, out float distance);
        return map.InverseTransformPoint(ray.GetPoint(distance));
    }

    private void Move(Vector2 delta)
    {
        if (delta == Vector2.zero) return;
        // Clamp the view center, accounting for the perspective camera's offset.
        Vector3 center = MapPoint(mapCamera.pixelRect.center);
        delta.x = Mathf.Clamp(center.x + delta.x, centerBounds.xMin, centerBounds.xMax) - center.x;
        delta.y = Mathf.Clamp(center.y + delta.y, centerBounds.yMin, centerBounds.yMax) - center.y;
        transform.position += map.TransformVector(delta);
        focusTarget = null;
        CheckFocus();
    }

    private void LateUpdate()
    {
        if (mapCamera == null || map == null) return;
        var keys = Keyboard.current;
        CheckFocus();

        if (!confirmed && focusTarget == null && keys != null && keys.spaceKey.wasPressedThisFrame)
        {
            if (focusedStage)
            {
                SelectStage(focusedStage);
                return;
            }
            BeginFocus();
        }

        var pointer = Pointer.current;
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (dragging == null && pointer != null && pointer.press.wasPressedThisFrame && !overUI)
        {
            dragging = pointer;
            anchor = MapPoint(pointer.position.ReadValue());
        }
        if (dragging != null)
        {
            if (dragging.added && dragging.press.isPressed)
            {
                Vector2 screen = dragging.position.ReadValue();
                Move(anchor - MapPoint(screen));
                anchor = MapPoint(screen);
                return;
            }
            dragging = null;
        }

        Vector2 axis = Gamepad.current?.leftStick.ReadValue() ?? Vector2.zero;
        if (keys != null)
        {
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) axis.x--;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) axis.x++;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) axis.y++;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) axis.y--;
        }
        Vector2 delta = Vector2.ClampMagnitude(axis, 1f) * (speed * Time.unscaledDeltaTime);
        if (!overUI && Mouse.current != null)
            delta += WheelDelta(Mouse.current.scroll.ReadValue());
        Move(delta);
        if (focusTarget != null && focusTarget.isActiveAndEnabled)
        {
            focusElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(focusElapsed / Mathf.Max(0.01f, focusDuration));
            transform.position = Vector3.Lerp(focusStart, focusTarget.transform.position, t);
            if (t < 1f) return;
            focusedStage = focusTarget;
        }
        focusTarget = null;
    }
}
