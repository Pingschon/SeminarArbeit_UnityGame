// Belohnungs-Labor · Eingabe für beide Unity-Input-Systeme (neues Input System und altes Input Manager).
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BelohnungsLabor
{
    public enum Key2 { Space, Escape, One, Two, R, Tab, M }

    public static class InputX
    {
        public static Vector2 MouseScreen
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }
        public static bool ClickDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }
        public static bool Down(Key2 k)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; if (kb == null) return false;
            switch (k)
            {
                case Key2.Space: return kb.spaceKey.wasPressedThisFrame;
                case Key2.Escape: return kb.escapeKey.wasPressedThisFrame;
                case Key2.One: return kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
                case Key2.Two: return kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
                case Key2.R: return kb.rKey.wasPressedThisFrame;
                case Key2.Tab: return kb.tabKey.wasPressedThisFrame;
                case Key2.M: return kb.mKey.wasPressedThisFrame;
            }
            return false;
#else
            switch (k)
            {
                case Key2.Space: return Input.GetKeyDown(KeyCode.Space);
                case Key2.Escape: return Input.GetKeyDown(KeyCode.Escape);
                case Key2.One: return Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
                case Key2.Two: return Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
                case Key2.R: return Input.GetKeyDown(KeyCode.R);
                case Key2.Tab: return Input.GetKeyDown(KeyCode.Tab);
                case Key2.M: return Input.GetKeyDown(KeyCode.M);
            }
            return false;
#endif
        }
    }
}
