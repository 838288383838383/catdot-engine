namespace CatDot.Core
{
    public enum KeyState
    {
        Released,
        Pressed,
        Held
    }

    public enum MouseButton
    {
        Left = 0,
        Right = 1,
        Middle = 2,
        Button4 = 3,
        Button5 = 4
    }

    public static class Input
    {
        private static readonly System.Collections.Generic.Dictionary<Key, KeyState> _keyStates = new System.Collections.Generic.Dictionary<Key, KeyState>();
        private static readonly System.Collections.Generic.Dictionary<MouseButton, KeyState> _mouseButtonStates = new System.Collections.Generic.Dictionary<MouseButton, KeyState>();
        private static float _mouseX;
        private static float _mouseY;
        private static float _mouseDeltaX;
        private static float _mouseDeltaY;
        private static float _scrollDelta;

        public static void Initialize()
        {
            foreach (Key key in System.Enum.GetValues(typeof(Key)))
            {
                _keyStates[key] = KeyState.Released;
            }

            foreach (MouseButton button in System.Enum.GetValues(typeof(MouseButton)))
            {
                _mouseButtonStates[button] = KeyState.Released;
            }
        }

        public static bool IsKeyPressed(Key key)
        {
            KeyState state;
            return _keyStates.TryGetValue(key, out state) && state == KeyState.Pressed;
        }

        public static bool IsKeyReleased(Key key)
        {
            KeyState state;
            return _keyStates.TryGetValue(key, out state) && state == KeyState.Released;
        }

        public static bool IsKeyHeld(Key key)
        {
            KeyState state;
            return _keyStates.TryGetValue(key, out state) && state == KeyState.Held;
        }

        public static bool IsKeyDown(Key key) { return IsKeyHeld(key) || IsKeyPressed(key); }

        public static bool IsMouseButtonPressed(MouseButton button)
        {
            KeyState state;
            return _mouseButtonStates.TryGetValue(button, out state) && state == KeyState.Pressed;
        }

        public static bool IsMouseButtonReleased(MouseButton button)
        {
            KeyState state;
            return _mouseButtonStates.TryGetValue(button, out state) && state == KeyState.Released;
        }

        public static bool IsMouseButtonHeld(MouseButton button)
        {
            KeyState state;
            return _mouseButtonStates.TryGetValue(button, out state) && state == KeyState.Held;
        }

        public static bool IsMouseButtonDown(MouseButton button) { return IsMouseButtonHeld(button) || IsMouseButtonPressed(button); }

        public static float MouseX => _mouseX;
        public static float MouseY => _mouseY;
        public static float MouseDeltaX => _mouseDeltaX;
        public static float MouseDeltaY => _mouseDeltaY;
        public static float ScrollDelta => _scrollDelta;

        public static void UpdateKey(Key key, bool pressed)
        {
            KeyState current;
            _keyStates.TryGetValue(key, out current);
            if (pressed && current == KeyState.Released)
                _keyStates[key] = KeyState.Pressed;
            else if (pressed && (current == KeyState.Pressed || current == KeyState.Held))
                _keyStates[key] = KeyState.Held;
            else if (!pressed)
                _keyStates[key] = KeyState.Released;
        }

        public static void UpdateMouseButton(MouseButton button, bool pressed)
        {
            KeyState current;
            _mouseButtonStates.TryGetValue(button, out current);
            if (pressed && current == KeyState.Released)
                _mouseButtonStates[button] = KeyState.Pressed;
            else if (pressed && (current == KeyState.Pressed || current == KeyState.Held))
                _mouseButtonStates[button] = KeyState.Held;
            else if (!pressed)
                _mouseButtonStates[button] = KeyState.Released;
        }

        public static void UpdateMousePosition(float x, float y)
        {
            _mouseDeltaX = x - _mouseX;
            _mouseDeltaY = y - _mouseY;
            _mouseX = x;
            _mouseY = y;
        }

        public static void UpdateScroll(float delta)
        {
            _scrollDelta = delta;
        }

        public static void EndFrame()
        {
            _mouseDeltaX = 0;
            _mouseDeltaY = 0;
            _scrollDelta = 0;

            var keys = new System.Collections.Generic.List<Key>(_keyStates.Keys);
            foreach (var key in keys)
            {
                if (_keyStates[key] == KeyState.Pressed)
                    _keyStates[key] = KeyState.Held;
            }

            var buttons = new System.Collections.Generic.List<MouseButton>(_mouseButtonStates.Keys);
            foreach (var button in buttons)
            {
                if (_mouseButtonStates[button] == KeyState.Pressed)
                    _mouseButtonStates[button] = KeyState.Held;
            }
        }
    }

    public enum Key
    {
        A, B, C, D, E, F, G, H, I, J, K, L, M,
        N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        Space, Enter, Escape, Backspace, Tab, CapsLock,
        LeftShift, RightShift, LeftControl, RightControl,
        LeftAlt, RightAlt, LeftSuper, RightSuper,
        Up, Down, Left, Right,
        Insert, Delete, Home, End, PageUp, PageDown,
        PrintScreen, ScrollLock, Pause, NumLock,
        Backquote, Minus, Equal, LeftBracket, RightBracket,
        Backslash, Semicolon, Apostrophe, Comma, Period, Slash
    }
}
