using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Keyboard input that works with the old Input Manager, the new Input System, or both.</summary>
public static class GameInput
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    static Keyboard K { get { return Keyboard.current; } }

    public static float Horizontal
    {
        get
        {
            var k = K; if (k == null) return 0f;
            float h = 0f;
            if (k.leftArrowKey.isPressed || k.aKey.isPressed) h -= 1f;
            if (k.rightArrowKey.isPressed || k.dKey.isPressed) h += 1f;
            return h;
        }
    }
    public static bool JumpDown { get { var k = K; return k != null && (k.spaceKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.zKey.wasPressedThisFrame); } }
    public static bool JumpHeld { get { var k = K; return k != null && (k.spaceKey.isPressed || k.upArrowKey.isPressed || k.wKey.isPressed || k.zKey.isPressed); } }
    public static bool Run { get { var k = K; return k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed || k.xKey.isPressed); } }
    public static bool ConfirmDown { get { var k = K; return k != null && (k.enterKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame); } }
#else
    public static float Horizontal { get { return Input.GetAxisRaw("Horizontal"); } }
    public static bool JumpDown { get { return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z); } }
    public static bool JumpHeld { get { return Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z); } }
    public static bool Run { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.X); } }
    public static bool ConfirmDown { get { return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space); } }
#endif
}
