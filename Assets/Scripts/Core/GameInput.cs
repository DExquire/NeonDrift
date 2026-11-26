using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace NeonDrift.Core
{
    /// <summary>
    /// Single entry point for all player input. Uses the legacy Input Manager when it is enabled,
    /// otherwise the Input System package, so the project works with either "Active Input Handling" setting.
    /// </summary>
    public static class GameInput
    {
        enum Action { Up, Down, Left, Right, Handbrake, Nitro, Pause, Restart, Confirm }

        /// <summary>-1..1, W/Up accelerates, S/Down brakes and reverses.</summary>
        public static float Throttle { get { return (Held(Action.Up) ? 1f : 0f) - (Held(Action.Down) ? 1f : 0f); } }
        /// <summary>-1..1, A/Left steers left.</summary>
        public static float Steer { get { return (Held(Action.Right) ? 1f : 0f) - (Held(Action.Left) ? 1f : 0f); } }
        public static bool Handbrake { get { return Held(Action.Handbrake); } }
        public static bool Nitro { get { return Held(Action.Nitro); } }
        public static bool PausePressed { get { return Pressed(Action.Pause); } }
        public static bool RestartPressed { get { return Pressed(Action.Restart); } }
        public static bool ConfirmPressed { get { return Pressed(Action.Confirm); } }
        public static bool LeftPressed { get { return Pressed(Action.Left); } }
        public static bool RightPressed { get { return Pressed(Action.Right); } }
        public static bool UpPressed { get { return Pressed(Action.Up); } }
        public static bool DownPressed { get { return Pressed(Action.Down); } }

        public static bool PointerOverUI
        {
            get { return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); }
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        static readonly KeyCode[] DigitKeys =
        {
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
            KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0
        };
        static readonly KeyCode[] PadKeys =
        {
            KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5,
            KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9, KeyCode.Keypad0
        };

        /// <summary>Returns 1..10 for number keys 1..9,0 pressed this frame, or 0.</summary>
        public static int NumberPressed()
        {
            for (int i = 0; i < DigitKeys.Length; i++)
                if (Input.GetKeyDown(DigitKeys[i]) || Input.GetKeyDown(PadKeys[i])) return i + 1;
            return 0;
        }

        public static Vector2 MousePosition { get { return Input.mousePosition; } }

        static bool Held(Action a)
        {
            switch (a)
            {
                case Action.Up: return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
                case Action.Down: return Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
                case Action.Left: return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
                case Action.Right: return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
                case Action.Handbrake: return Input.GetKey(KeyCode.Space);
                case Action.Nitro: return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                case Action.Pause: return Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.P);
                case Action.Restart: return Input.GetKey(KeyCode.R);
                case Action.Confirm: return Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
            }
            return false;
        }

        static bool Pressed(Action a)
        {
            switch (a)
            {
                case Action.Up: return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
                case Action.Down: return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
                case Action.Left: return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
                case Action.Right: return Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
                case Action.Handbrake: return Input.GetKeyDown(KeyCode.Space);
                case Action.Nitro: return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
                case Action.Pause: return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
                case Action.Restart: return Input.GetKeyDown(KeyCode.R);
                case Action.Confirm: return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            }
            return false;
        }
#elif ENABLE_INPUT_SYSTEM
        static readonly Key[] DigitKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0
        };
        static readonly Key[] PadKeys =
        {
            Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5,
            Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9, Key.Numpad0
        };

        /// <summary>Returns 1..10 for number keys 1..9,0 pressed this frame, or 0.</summary>
        public static int NumberPressed()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return 0;
            for (int i = 0; i < DigitKeys.Length; i++)
                if (k[DigitKeys[i]].wasPressedThisFrame || k[PadKeys[i]].wasPressedThisFrame) return i + 1;
            return 0;
        }

        public static Vector2 MousePosition
        {
            get { return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; }
        }

        static bool Held(Action a)
        {
            Keyboard k = Keyboard.current;
            if (k == null) return false;
            switch (a)
            {
                case Action.Up: return k.wKey.isPressed || k.upArrowKey.isPressed;
                case Action.Down: return k.sKey.isPressed || k.downArrowKey.isPressed;
                case Action.Left: return k.aKey.isPressed || k.leftArrowKey.isPressed;
                case Action.Right: return k.dKey.isPressed || k.rightArrowKey.isPressed;
                case Action.Handbrake: return k.spaceKey.isPressed;
                case Action.Nitro: return k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                case Action.Pause: return k.escapeKey.isPressed || k.pKey.isPressed;
                case Action.Restart: return k.rKey.isPressed;
                case Action.Confirm: return k.enterKey.isPressed || k.numpadEnterKey.isPressed;
            }
            return false;
        }

        static bool Pressed(Action a)
        {
            Keyboard k = Keyboard.current;
            if (k == null) return false;
            switch (a)
            {
                case Action.Up: return k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
                case Action.Down: return k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame;
                case Action.Left: return k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame;
                case Action.Right: return k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame;
                case Action.Handbrake: return k.spaceKey.wasPressedThisFrame;
                case Action.Nitro: return k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame;
                case Action.Pause: return k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame;
                case Action.Restart: return k.rKey.wasPressedThisFrame;
                case Action.Confirm: return k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            }
            return false;
        }
#else
        public static int NumberPressed() { return 0; }
        public static Vector2 MousePosition { get { return Vector2.zero; } }
        static bool Held(Action a) { return false; }
        static bool Pressed(Action a) { return false; }
#endif
    }
}
