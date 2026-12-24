using UnityEngine.InputSystem;
using UnityEngine;

internal sealed class GameplayInput
{
    private InputAction tiltAction;
    private InputAction skillAction;
    private InputAction boostAction;
    private InputAction restartAction;
    private InputAction pauseAction;


    public Vector2 Tilt => Vector2.ClampMagnitude(tiltAction.ReadValue<Vector2>(), 1f);
    public bool Boost => boostAction.IsPressed();
    public bool SkillPressed => skillAction.WasPressedThisFrame();
    public bool SkillHeld => skillAction.IsPressed();
    public bool Pause => pauseAction.WasPressedThisFrame();
    public bool Restart => restartAction.WasPressedThisFrame();

    public GameplayInput()
    {
        tiltAction = new InputAction("Tilt Stage", InputActionType.Value, expectedControlType: "Vector2");
        tiltAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        tiltAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        tiltAction.AddBinding("<Gamepad>/leftStick");

        skillAction = new InputAction("Ball Skill", InputActionType.Button);
        skillAction.AddBinding("<Keyboard>/space");
        skillAction.AddBinding("<Gamepad>/buttonWest");

        boostAction = new InputAction("Boost Tilt", InputActionType.Button);
        boostAction.AddBinding("<Keyboard>/leftShift");
        boostAction.AddBinding("<Keyboard>/rightShift");
        boostAction.AddBinding("<Gamepad>/buttonSouth");

        restartAction = new InputAction("Restart Prototype", InputActionType.Button);
        restartAction.AddBinding("<Keyboard>/r");
        pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");

        SetInputEnabled(true);
    }

    public void SetInputEnabled(bool enabled)
    {
        SetActionEnabled(tiltAction, enabled);
        SetActionEnabled(skillAction, enabled);
        SetActionEnabled(boostAction, enabled);
        SetActionEnabled(restartAction, enabled);
        SetActionEnabled(pauseAction, enabled);
    }

    private static void SetActionEnabled(InputAction action, bool enabled)
    {
        if (action == null)
        {
            return;
        }

        if (enabled && !action.enabled)
        {
            action.Enable();
        }
        else if (!enabled && action.enabled)
        {
            action.Disable();
        }
    }

    public void Dispose()
    {
        tiltAction?.Dispose();
        skillAction?.Dispose();
        boostAction?.Dispose();
        restartAction?.Dispose();
        pauseAction?.Dispose();
    }
}
