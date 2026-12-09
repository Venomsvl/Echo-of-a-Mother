using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// One shared set of input actions for the whole game, loaded from
/// Resources/GameControls.inputactions (Keyboard&Mouse and Gamepad schemes).
/// Gameplay scripts read actions from here instead of reading devices directly.
/// </summary>
public static class GameInput
{
    static InputActionAsset asset;

    public static InputActionAsset Asset
    {
        get
        {
            if (asset == null)
            {
                asset = Object.Instantiate(Resources.Load<InputActionAsset>("GameControls"));
                var map = asset.FindActionMap("Gameplay");
                // Crawl (added in code): C / Left Ctrl, B on Xbox, Circle on PlayStation.
                if (map.FindAction("Crawl") == null)
                {
                    var crawl = map.AddAction("Crawl", InputActionType.Button);
                    crawl.AddBinding("<Keyboard>/c");
                    crawl.AddBinding("<Keyboard>/leftCtrl");
                    crawl.AddBinding("<Gamepad>/buttonEast");
                }
                map.Enable();
            }
            return asset;
        }
    }

    public static InputActionMap Gameplay => Asset.FindActionMap("Gameplay");
    public static InputActionMap UI => Asset.FindActionMap("UI");

    public static InputAction Move => Gameplay["Move"];
    public static InputAction Look => Gameplay["Look"];
    public static InputAction Jump => Gameplay["Jump"];
    public static InputAction Sprint => Gameplay["Sprint"];
    public static InputAction Shrink => Gameplay["Shrink"];
    public static InputAction Grow => Gameplay["Grow"];
    public static InputAction UseTool => Gameplay["UseTool"];
    public static InputAction SwitchTool => Gameplay["SwitchTool"];
    public static InputAction Interact => Gameplay["Interact"];
    public static InputAction Pause => Gameplay["Pause"];
    public static InputAction Crawl => Gameplay["Crawl"];

    /// <summary>Switch between gameplay controls and menu controls (pause, title screen).</summary>
    public static void UseMenus(bool menus)
    {
        if (menus) { Gameplay.Disable(); UI.Enable(); }
        else { UI.Disable(); Gameplay.Enable(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => asset = null; // works with "Enter Play Mode" options that skip domain reload
}
