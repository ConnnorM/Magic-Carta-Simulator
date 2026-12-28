using UnityEngine;
using UnityEngine.InputSystem;

// A single Joy-Con held sideways. The Switch layout reports a Joy-Con as a Gamepad,
// but only one stick and one set of four buttons actually exist on it
public class JoyConGamepadInput : ICursorInput
{
    private readonly Gamepad pad;
    private readonly bool isRight;   // true = Joy-Con R, false = Joy-Con L
    InputDevice ICursorInput.Device => pad;
    private readonly string deviceName;
    public string DeviceName => deviceName;

    // Change this if your CursorInputType enum has a Joy-Con value
    public CursorInputType InputType => CursorInputType.Gamepad;

    // Joy-Con sticks reach about +/-1 in most directions, but only about 0.6 when pushed
    // toward the face buttons (down on an upright L, up on an upright R).
    // The Switch fixes this using factory calibration data that Unity doesn't read
    private const float FullRange = 1.0f;
    private const float ShortRange = 0.6f;

    // Joy-Cons rest slightly off-center and worn ones drift, so ignore small readings.
    // Shouldn't noticeably affect healthy controllers
    private const float Deadzone = 0.2f;

    public JoyConGamepadInput(Gamepad pad, bool isRight)
    {
        this.pad = pad;
        this.isRight = isRight;
        this.deviceName = pad.displayName;
    }

    // Maps a raw axis reading to -1..1, where each side of center can have its own full-tilt value
    private static float Scale(float v, float negativeRange, float positiveRange)
    {
        return v >= 0f
            ? Mathf.Clamp01(v / positiveRange)
            : -Mathf.Clamp01(-v / negativeRange);
    }

    public void Drive(PlayerCursor cursor, float deltaTime)
    {
        // Skip if the device was removed (sleep, disconnect) so we don't throw every frame
        if (!pad.added) return;

        // Each Joy-Con only fills in its own stick. The other one reads as a stuck corner
        Vector2 raw = isRight ? pad.rightStick.ReadValue() : pad.leftStick.ReadValue();

        // Stretch each direction so it reaches full speed.
        // The short side of y is toward the face buttons: negative on the L, positive on the R
        raw.x = Scale(raw.x, FullRange, FullRange);
        raw.y = isRight
            ? Scale(raw.y, FullRange, ShortRange)
            : Scale(raw.y, ShortRange, FullRange);

        // Deadzone, then rescale so movement starts smoothly at 0 instead of jumping
        float mag = raw.magnitude;
        if (mag < Deadzone)
        {
            raw = Vector2.zero;
        }
        else
        {
            raw = raw.normalized * ((mag - Deadzone) / (1f - Deadzone));
        }

        // Rotate to match how the controller is held sideways
        // L is turned 90 degrees counter-clockwise, R is turned 90 degrees clockwise
        Vector2 dir = isRight ? new Vector2(raw.y, -raw.x) : new Vector2(-raw.y, raw.x);

        // The d-pad is deliberately not used for movement. On a Joy-Con L it is the four buttons
        dir = Vector2.ClampMagnitude(dir, 1f);
        cursor.MoveBy(dir * cursor.Speed * deltaTime);
    }

    public bool SelectPressedThisFrame()
    {
        // Skip if the device was removed
        if (!pad.added) return false;

        if (isRight)
        {
            // Joy-Con R: any of the four face buttons selects
            return pad.buttonSouth.wasPressedThisFrame
                || pad.buttonEast.wasPressedThisFrame
                || pad.buttonWest.wasPressedThisFrame
                || pad.buttonNorth.wasPressedThisFrame;
        }

        // Joy-Con L: its four buttons come through as the d-pad, and any of them selects
        return pad.dpad.up.wasPressedThisFrame
            || pad.dpad.down.wasPressedThisFrame
            || pad.dpad.left.wasPressedThisFrame
            || pad.dpad.right.wasPressedThisFrame;
    }
}