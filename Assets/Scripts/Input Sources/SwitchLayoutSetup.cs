using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.Switch;
#if UNITY_EDITOR
using UnityEditor;
[InitializeOnLoad]   // runs when the editor loads or scripts recompile
#endif

public class SwitchLayoutSetup
{
    static SwitchLayoutSetup()
    {
        // Lic controller: vendor/product ID read as 0, so match on its name instead
        InputSystem.RegisterLayoutMatcher<SwitchProControllerHID>(
            new InputDeviceMatcher().WithInterface("HID").WithProduct("Lic Pro Controller"));

        // Joy-Con L (0x2006) and R (0x2007), both vendor 0x57E
        InputSystem.RegisterLayoutMatcher<SwitchProControllerHID>(
            new InputDeviceMatcher().WithInterface("HID")
                .WithCapability("vendorId", 0x57E).WithCapability("productId", 0x2006));
        InputSystem.RegisterLayoutMatcher<SwitchProControllerHID>(
            new InputDeviceMatcher().WithInterface("HID")
                .WithCapability("vendorId", 0x57E).WithCapability("productId", 0x2007));
    }

    // Forces the static constructor above to run in a built game
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeInPlayer() { }
}