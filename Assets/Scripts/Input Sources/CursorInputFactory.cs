using UnityEngine.InputSystem;

public static class CursorInputFactory
{
    // Returns the correct input for a device, or null if it can't be used as a player input (EX: no mice in gameplay)
    public static ICursorInput Create(InputDevice device)
    {
        string product = device.description.product ?? "";
        bool isJoyConL = product.Contains("Joy-Con (L)");
        bool isJoyConR = product.Contains("Joy-Con (R)");
        switch (device)
        {
            case Keyboard kb:
                return new KeyboardInput(kb);

            // Single Joy-Cons show up as Gamepads (via the Switch layout), so catch them
            // BEFORE the generic Gamepad case below, or they'd be treated like a full controller
            case Gamepad pad when isJoyConL || isJoyConR:
                return new JoyConGamepadInput(pad, isJoyConR);   // second argument: true = right Joy-Con

            case Gamepad pad:
                return new GamepadInput(pad);

            // Kept as a fallback in case the Switch layout doesn't get applied to a Joy-Con
            case Joystick js when js.displayName.Contains("Joy-Con"):
                return new JoyConInput(js, new[] { "trigger", "button2", "button3", "button4" }, 0f);

            case Joystick js:
                return new JoystickInput(js);

            default:
                return null;
        }
    }
}