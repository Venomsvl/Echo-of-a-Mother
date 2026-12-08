using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Which kind of device the player used last. Drives on-screen button prompts.</summary>
public enum InputFamily { KeyboardMouse, Xbox, PlayStation }

/// <summary>
/// Watches every input event and remembers the last device family used
/// (keyboard/mouse, Xbox-style gamepad, or PlayStation DualShock 4 / DualSense).
/// </summary>
public static class InputDeviceTracker
{
    public static InputFamily Current { get; private set; } = InputFamily.KeyboardMouse;
    public static event Action<InputFamily> Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Current = Gamepad.current != null && Keyboard.current == null ? FamilyOf(Gamepad.current) : InputFamily.KeyboardMouse;
        InputSystem.onEvent -= OnEvent;
        InputSystem.onEvent += OnEvent;
    }

    static void OnEvent(InputEventPtr e, InputDevice device)
    {
        if (!e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>()) return;
        if (device is Gamepad pad)
        {
            // Ignore stick drift: only count real presses or clear stick movement.
            bool active = false;
            foreach (var c in e.EnumerateChangedControls(device, 0.4f)) { active = true; break; }
            if (active) Set(FamilyOf(pad));
        }
        else if (device is Keyboard || device is Mouse)
        {
            foreach (var c in e.EnumerateChangedControls(device, 0.01f))
            {
                // Mouse movement or keys both count.
                Set(InputFamily.KeyboardMouse);
                break;
            }
        }
    }

    static InputFamily FamilyOf(Gamepad pad) => pad is DualShockGamepad ? InputFamily.PlayStation : InputFamily.Xbox; // DualSense derives from DualShockGamepad

    static void Set(InputFamily f)
    {
        if (f == Current) return;
        Current = f;
        Changed?.Invoke(f);
    }
}
