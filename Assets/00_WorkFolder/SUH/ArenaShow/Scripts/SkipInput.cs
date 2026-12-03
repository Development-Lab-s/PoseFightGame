using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public static class SkipInput
    {
        public static bool Pressed(bool withMouse) => Any(withMouse, static button => button.wasPressedThisFrame);

        public static bool Held(bool withMouse) => Any(withMouse, static button => button.isPressed);

        private static bool Any(bool withMouse, Func<ButtonControl, bool> test)
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            if (keyboard != null && test(keyboard.anyKey)) return true;
            if (withMouse && mouse != null && test(mouse.leftButton)) return true;
            return pad != null && (test(pad.buttonSouth) || test(pad.startButton));
        }
    }
}
