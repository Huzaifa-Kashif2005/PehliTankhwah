using UnityEngine;
using UnityEngine.InputSystem;

namespace PehliTankhwah
{
    public interface IInputSource
    {
        float Steer { get; }      // -1 left, +1 right
        float Throttle { get; }   // -1 brake, 0 cruise, +1 full
        bool KickPressed { get; } // SPACE: kick-start, confirm, skip the footage
        bool SkipPressed { get; } // ENTER: skip a cutscene
        int Choice { get; }       // 1 give, 2 refuse, 0 nothing yet
    }

    /// <summary>The only place that reads the keyboard or gamepad. Tests swap Source.</summary>
    public static class GameInput
    {
        public static IInputSource Source = new DeviceInput();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSource() => Source = new DeviceInput();

        sealed class DeviceInput : IInputSource
        {
            public float Steer
            {
                get
                {
                    float v = 0f;
                    var k = Keyboard.current;
                    if (k != null)
                    {
                        if (k.aKey.isPressed || k.leftArrowKey.isPressed) v -= 1f;
                        if (k.dKey.isPressed || k.rightArrowKey.isPressed) v += 1f;
                    }
                    var g = Gamepad.current;
                    if (g != null) v += g.leftStick.x.ReadValue();
                    return Mathf.Clamp(v, -1f, 1f);
                }
            }

            public float Throttle
            {
                get
                {
                    float v = 0f;
                    var k = Keyboard.current;
                    if (k != null)
                    {
                        if (k.wKey.isPressed || k.upArrowKey.isPressed) v += 1f;
                        if (k.sKey.isPressed || k.downArrowKey.isPressed) v -= 1f;
                    }
                    var g = Gamepad.current;
                    if (g != null) v += g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue();
                    return Mathf.Clamp(v, -1f, 1f);
                }
            }

            public bool KickPressed =>
                (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

            public bool SkipPressed =>
                (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

            public int Choice
            {
                get
                {
                    var k = Keyboard.current;
                    if (k != null)
                    {
                        if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) return 1;
                        if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) return 2;
                    }
                    var g = Gamepad.current;
                    if (g != null)
                    {
                        if (g.buttonWest.wasPressedThisFrame) return 1;
                        if (g.buttonEast.wasPressedThisFrame) return 2;
                    }
                    return 0;
                }
            }
        }
    }
}
