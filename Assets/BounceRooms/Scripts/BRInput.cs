using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BounceRooms
{
    // Works with either Unity input backend. No Input Actions asset required.
    public static class BRInput
    {
        public static bool Key(KeyCode code, bool pressed = false)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            UnityEngine.InputSystem.Controls.KeyControl control = null;
            switch (code)
            {
                case KeyCode.W: control = k.wKey; break;
                case KeyCode.A: control = k.aKey; break;
                case KeyCode.S: control = k.sKey; break;
                case KeyCode.D: control = k.dKey; break;
                case KeyCode.E: control = k.eKey; break;
                case KeyCode.R: control = k.rKey; break;
                case KeyCode.F: control = k.fKey; break;
                case KeyCode.Space: control = k.spaceKey; break;
                case KeyCode.Escape: control = k.escapeKey; break;
                case KeyCode.LeftShift: control = k.leftShiftKey; break;
            }
            return control != null && (pressed ? control.wasPressedThisFrame : control.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return pressed ? Input.GetKeyDown(code) : Input.GetKey(code);
#else
            return false;
#endif
        }

        public static bool Click()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        public static Vector2 Look()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current == null ? Vector2.zero : Mouse.current.delta.ReadValue() * 0.08f;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 1.6f;
#else
            return Vector2.zero;
#endif
        }

        public static Vector2 Move()
        {
            return Vector2.ClampMagnitude(new Vector2(
                (Key(KeyCode.D) ? 1 : 0) - (Key(KeyCode.A) ? 1 : 0),
                (Key(KeyCode.W) ? 1 : 0) - (Key(KeyCode.S) ? 1 : 0)), 1);
        }
    }
}
