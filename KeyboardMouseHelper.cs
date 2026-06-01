using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using WindowsInput;
using WindowsInput.Native;

namespace Magic_Gamepad
{
    public class KeyboardMouseHelper
    {
        private InputSimulator _inputSimulator;

        public Dictionary<string, Action> _commands;
        [DllImport("user32.dll", SetLastError = true)] private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        public KeyboardMouseHelper()
        {
            _inputSimulator = new InputSimulator();
            _commands = new Dictionary<string, Action>
            {
                ["enter_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.RETURN),
                ["enter_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.RETURN),

                ["tab_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.TAB),
                ["tab_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.TAB),

                ["up_arrow_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.UP),
                ["up_arrow_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.UP),

                ["down_arrow_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.DOWN),
                ["down_arrow_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.DOWN),

                ["left_arrow_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.LEFT),
                ["left_arrow_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LEFT),

                ["right_arrow_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.RIGHT),
                ["right_arrow_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.RIGHT),

                ["backspace_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.BACK),
                ["backspace_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.BACK),

                ["ctrl_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.CONTROL),
                ["ctrl_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.CONTROL),

                ["alt_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.LMENU),
                ["alt_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LMENU),

                ["delete_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.DELETE),
                ["delete_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.DELETE),

                ["win_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.LWIN),
                ["win_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LWIN),

                ["esc_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.ESCAPE),
                ["esc_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.ESCAPE),

                ["home_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.HOME),
                ["home_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.HOME),

                ["end_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.END),
                ["end_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.END),

                ["pgup_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.PRIOR),
                ["pgup_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.PRIOR),

                ["pgdown_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.NEXT),
                ["pgdown_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.NEXT),

                ["shift_down"] = () => _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.SHIFT),
                ["shift_up"] = () => _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.SHIFT),

                ["play"] = () => _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.MEDIA_PLAY_PAUSE),
                ["down"] = () => _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.VOLUME_DOWN),
                ["up"] = () => _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.VOLUME_UP),
                ["prev"] = () => _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.MEDIA_PREV_TRACK),
                ["next"] = () => _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.MEDIA_NEXT_TRACK),
                ["mute"] = () => _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.VOLUME_MUTE),

                ["mousedown"] = () => _inputSimulator.Mouse.LeftButtonDown(),
                ["mouseup"] = () => _inputSimulator.Mouse.LeftButtonUp(),

                ["rmb_down"] = () => _inputSimulator.Mouse.RightButtonDown(),
                ["rmb_up"] = () => _inputSimulator.Mouse.RightButtonUp(),

                ["mmb_down"] = () => mouse_event(0x0020, 0, 0, 0, UIntPtr.Zero),
                ["mmb_up"] = () => mouse_event(0x0040, 0, 0, 0, UIntPtr.Zero),

                ["lmb"] = () => _inputSimulator.Mouse.LeftButtonClick(),
                ["rmb"] = () => _inputSimulator.Mouse.RightButtonClick(),
                ["mmb"] = () =>
                {
                    // Simulate middle mouse button down
                    mouse_event(0x0020, 0, 0, 0, UIntPtr.Zero);

                    // Simulate middle mouse button up
                    mouse_event(0x0040, 0, 0, 0, UIntPtr.Zero);
                },
            };
        }
        public void releaseKeys()
        {
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.RETURN);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.TAB);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.UP);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.DOWN);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LEFT);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.RIGHT);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.BACK);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.CONTROL);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LMENU);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.DELETE);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LWIN);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.ESCAPE);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.HOME);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.END);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.PRIOR);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.NEXT);
            _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.SHIFT);

            // Only release mouse buttons if they are actually held down
            if ((GetAsyncKeyState(0x01) & 0x8000) != 0) // VK_LBUTTON
                _inputSimulator.Mouse.LeftButtonUp();

            if ((GetAsyncKeyState(0x02) & 0x8000) != 0) // VK_RBUTTON
                _inputSimulator.Mouse.RightButtonUp();

            if ((GetAsyncKeyState(0x04) & 0x8000) != 0) // VK_MBUTTON
                mouse_event(0x0040, 0, 0, 0, UIntPtr.Zero); // MMB up
        }
        private VirtualKeyCode CharToVKey(char character)
        {
            switch (char.ToUpper(character))
            {
                case 'A': return VirtualKeyCode.VK_A;
                case 'B': return VirtualKeyCode.VK_B;
                case 'C': return VirtualKeyCode.VK_C;
                case 'D': return VirtualKeyCode.VK_D;
                case 'E': return VirtualKeyCode.VK_E;
                case 'F': return VirtualKeyCode.VK_F;
                case 'G': return VirtualKeyCode.VK_G;
                case 'H': return VirtualKeyCode.VK_H;
                case 'I': return VirtualKeyCode.VK_I;
                case 'J': return VirtualKeyCode.VK_J;
                case 'K': return VirtualKeyCode.VK_K;
                case 'L': return VirtualKeyCode.VK_L;
                case 'M': return VirtualKeyCode.VK_M;
                case 'N': return VirtualKeyCode.VK_N;
                case 'O': return VirtualKeyCode.VK_O;
                case 'P': return VirtualKeyCode.VK_P;
                case 'Q': return VirtualKeyCode.VK_Q;
                case 'R': return VirtualKeyCode.VK_R;
                case 'S': return VirtualKeyCode.VK_S;
                case 'T': return VirtualKeyCode.VK_T;
                case 'U': return VirtualKeyCode.VK_U;
                case 'V': return VirtualKeyCode.VK_V;
                case 'W': return VirtualKeyCode.VK_W;
                case 'X': return VirtualKeyCode.VK_X;
                case 'Y': return VirtualKeyCode.VK_Y;
                case 'Z': return VirtualKeyCode.VK_Z;
                case '0': return VirtualKeyCode.VK_0;
                case '1': return VirtualKeyCode.VK_1;
                case '2': return VirtualKeyCode.VK_2;
                case '3': return VirtualKeyCode.VK_3;
                case '4': return VirtualKeyCode.VK_4;
                case '5': return VirtualKeyCode.VK_5;
                case '6': return VirtualKeyCode.VK_6;
                case '7': return VirtualKeyCode.VK_7;
                case '8': return VirtualKeyCode.VK_8;
                case '9': return VirtualKeyCode.VK_9;
                default: throw new ArgumentException("Character not supported");
            }
        }
        public void HandleKeyboardTextInput(string textToType)
        {
            // Check if there is any content to type
            if (!string.IsNullOrEmpty(textToType))
            {
                string[] lines = textToType.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (string line in lines)
                {
                    Debug.WriteLine("(" + line.Trim() + ")");
                    if (line.Length > 1 || (line.Length == 1 && char.IsUpper(line[0])))
                    {
                        // Simulate typing each line
                        _inputSimulator.Keyboard.TextEntry(line.Trim());
                    }
                    else
                    {
                        _inputSimulator.Keyboard.KeyPress(CharToVKey(line[0]));
                    }

                    if (lines.Length > 1)
                    {
                        // Simulate pressing Enter (new line)
                        _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.RETURN);
                    }
                }
            }
            else
            {
                Debug.WriteLine("No valid content to type.");
            }
        }

        private float _scrollAccV = 0f;
        private float _scrollAccH = 0f;
        private int _speed = 1;
        private const float ScrollDivisor = 9f;
        public void ScrollMouseFromMessage(string message)
        {
            var parts = message.Split(',');
            if (parts.Length < 2) return;
            if (!int.TryParse(parts[1].Trim(), out int raw)) return;

            float amount = raw * _speed / ScrollDivisor;

            if (parts[0] == "v")
            {
                _scrollAccV += amount;
                int steps = (int)_scrollAccV;
                if (steps != 0)
                {
                    _inputSimulator.Mouse.VerticalScroll(steps);
                    _scrollAccV -= steps;
                }
            }
            else if (parts[0] == "h")
            {
                _scrollAccH += amount;
                int steps = (int)_scrollAccH;
                if (steps != 0)
                {
                    _inputSimulator.Mouse.HorizontalScroll(steps);
                    _scrollAccH -= steps;
                }
            }
        }
        public void MoveMouse(string message)
        {
            var parts = message.Split(',');
            if (parts.Length < 2)
                return;
            float sensitivity = 2;
            int x = (int)(int.Parse(parts[0].Trim()) * sensitivity);
            int y = (int)(int.Parse(parts[1].Trim()) * sensitivity);
            _inputSimulator.Mouse.MoveMouseBy(x, y);
        }
    }
}
