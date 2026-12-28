using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Reads keyboard + mouse and gamepad. The gamepad layout is KH3's default.</summary>
public static class GameInput
{
    const float MouseSpeed = 0.12f, StickSpeed = 190f;

    static Keyboard Keys => Keyboard.current;
    static Mouse Mouse => Mouse.current;
    static Gamepad Pad => Gamepad.current;

    /// <summary>L1 turns the face buttons into the magic shortcuts.</summary>
    public static bool ShortcutsHeld => Pad != null && Pad.leftShoulder.isPressed;
    static bool Face => Pad != null && !Pad.leftShoulder.isPressed;
    static bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

    public static Vector2 Move
    {
        get
        {
            var v = Vector2.zero;
            if (Keys != null)
            {
                if (Keys.wKey.isPressed || Keys.upArrowKey.isPressed) v.y += 1;
                if (Keys.sKey.isPressed || Keys.downArrowKey.isPressed) v.y -= 1;
                if (Keys.dKey.isPressed || Keys.rightArrowKey.isPressed) v.x += 1;
                if (Keys.aKey.isPressed || Keys.leftArrowKey.isPressed) v.x -= 1;
            }
            if (Pad != null) v += Pad.leftStick.ReadValue();
            return Vector2.ClampMagnitude(v, 1);
        }
    }

    /// <summary>Camera turn in degrees for this frame.</summary>
    public static Vector2 Look
    {
        get
        {
            var v = Vector2.zero;
            if (Mouse != null && CursorLocked) v += Mouse.delta.ReadValue() * MouseSpeed;
            if (Pad != null) v += Pad.rightStick.ReadValue() * (StickSpeed * Time.unscaledDeltaTime);
            return v;
        }
    }

    public static bool Attack => Mouse != null && CursorLocked && Mouse.leftButton.wasPressedThisFrame || Face && Pad.buttonSouth.wasPressedThisFrame;
    public static bool Jump => Keys != null && Keys.spaceKey.wasPressedThisFrame || Face && Pad.buttonEast.wasPressedThisFrame;
    public static bool JumpHeld => Keys != null && Keys.spaceKey.isPressed || Pad != null && Pad.buttonEast.isPressed;
    public static bool Dodge => Keys != null && Keys.leftShiftKey.wasPressedThisFrame || Face && Pad.buttonWest.wasPressedThisFrame;
    public static bool DodgeHeld => Keys != null && Keys.leftShiftKey.isPressed || Pad != null && Pad.buttonWest.isPressed;
    public static bool Situation => Keys != null && Keys.eKey.wasPressedThisFrame || Face && Pad.buttonNorth.wasPressedThisFrame;
    public static bool LockOn => Keys != null && Keys.tabKey.wasPressedThisFrame || Mouse != null && Mouse.middleButton.wasPressedThisFrame || Pad != null && Pad.rightShoulder.wasPressedThisFrame;
    public static bool AimHeld => Mouse != null && CursorLocked && Mouse.rightButton.isPressed || Pad != null && Pad.rightTrigger.isPressed;
    public static bool Retry => Keys != null && Keys.rKey.wasPressedThisFrame || Pad != null && Pad.startButton.wasPressedThisFrame;
    public static bool Help => Keys != null && Keys.hKey.wasPressedThisFrame || Pad != null && Pad.selectButton.wasPressedThisFrame;

    /// <summary>-1 or 1 when the player asks for the previous or next lock-on target.</summary>
    public static int SwitchTarget
    {
        get
        {
            float wheel = Mouse != null ? Mouse.scroll.ReadValue().y : 0;
            if (wheel > 0 || Pad != null && Pad.dpad.right.wasPressedThisFrame) return 1;
            if (wheel < 0 || Pad != null && Pad.dpad.left.wasPressedThisFrame) return -1;
            return 0;
        }
    }

    /// <summary>0 Fire, 1 Blizzard, 2 Thunder, 3 Cure, or -1.</summary>
    public static int Magic
    {
        get
        {
            if (Keys != null)
            {
                if (Keys.digit1Key.wasPressedThisFrame) return 0;
                if (Keys.digit2Key.wasPressedThisFrame) return 1;
                if (Keys.digit3Key.wasPressedThisFrame) return 2;
                if (Keys.digit4Key.wasPressedThisFrame) return 3;
            }
            if (!ShortcutsHeld) return -1;
            if (Pad.buttonSouth.wasPressedThisFrame) return 0;
            if (Pad.buttonWest.wasPressedThisFrame) return 1;
            if (Pad.buttonNorth.wasPressedThisFrame) return 2;
            if (Pad.buttonEast.wasPressedThisFrame) return 3;
            return -1;
        }
    }

    /// <summary>Click captures the mouse, Esc frees it.</summary>
    public static void UpdateCursor()
    {
        if (Keys != null && Keys.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        else if (Mouse != null && Mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = !CursorLocked;
    }
}
