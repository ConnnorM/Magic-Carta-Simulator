using UnityEngine.InputSystem;

public static class CursorInputFactory
{
    // Returns the correct input for a device, or null if it can't be used as a player input (EX: no mice in gameplay)
    public static ICursorInput Create(InputDevice device)
    {
        switch (device)
        {
            case Keyboard kb:
                return new KeyboardInput(kb);
            case Gamepad pad:
                return new GamepadInput(pad);
            case Joystick js when js.displayName.Contains("Joy-Con"):
                return new JoyConInput(js, new[] { "trigger", "button2", "button3", "button4" }, 0f);
            case Joystick js:
                return new JoystickInput(js);
            default:
                return null;
        }
    }
}