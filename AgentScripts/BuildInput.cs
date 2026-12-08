using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

// Generates Assets/_Game/Systems/Player/Resources/GameControls.inputactions from code,
// following the bindings table in Docs/GDD_Update_01.md. Re-run to regenerate.
public static class BuildInput
{
    const string KM = "Keyboard&Mouse";
    const string GP = "Gamepad";
    const string Dir = "Assets/_Game/Systems/Player/Resources";
    const string PathOut = Dir + "/GameControls.inputactions";

    public static string All()
    {
        var asset = ScriptableObject.CreateInstance<InputActionAsset>();
        asset.name = "GameControls";
        asset.AddControlScheme(KM).WithRequiredDevice("<Keyboard>").WithRequiredDevice("<Mouse>");
        asset.AddControlScheme(GP).WithRequiredDevice("<Gamepad>");

        // ---------------- Gameplay
        var g = asset.AddActionMap("Gameplay");
        var move = g.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w", KM).With("Down", "<Keyboard>/s", KM)
            .With("Left", "<Keyboard>/a", KM).With("Right", "<Keyboard>/d", KM);
        move.AddBinding("<Gamepad>/leftStick", groups: GP);

        var look = g.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
        look.AddBinding("<Mouse>/delta", groups: KM);
        look.AddBinding("<Gamepad>/rightStick", groups: GP);

        Button(g, "Jump", ("<Keyboard>/space", KM), ("<Gamepad>/buttonSouth", GP));
        Button(g, "Sprint", ("<Keyboard>/leftShift", KM), ("<Gamepad>/leftStickPress", GP));
        Button(g, "Shrink", ("<Keyboard>/q", KM), ("<Gamepad>/leftShoulder", GP));
        Button(g, "Grow", ("<Keyboard>/e", KM), ("<Gamepad>/rightShoulder", GP));
        Button(g, "UseTool", ("<Mouse>/leftButton", KM), ("<Gamepad>/rightTrigger", GP));
        Button(g, "SwitchTool", ("<Mouse>/scroll/up", KM), ("<Mouse>/scroll/down", KM), ("<Gamepad>/buttonNorth", GP));
        Button(g, "Interact", ("<Keyboard>/f", KM), ("<Gamepad>/buttonWest", GP));
        Button(g, "Pause", ("<Keyboard>/escape", KM), ("<Gamepad>/start", GP));

        // ---------------- UI (menus: fully navigable with D-pad / stick)
        var ui = asset.AddActionMap("UI");
        var nav = ui.AddAction("Navigate", InputActionType.PassThrough, expectedControlLayout: "Vector2");
        nav.AddBinding("<Gamepad>/leftStick", groups: GP);
        nav.AddBinding("<Gamepad>/dpad", groups: GP);
        nav.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w", KM).With("Down", "<Keyboard>/s", KM)
            .With("Left", "<Keyboard>/a", KM).With("Right", "<Keyboard>/d", KM);
        nav.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow", KM).With("Down", "<Keyboard>/downArrow", KM)
            .With("Left", "<Keyboard>/leftArrow", KM).With("Right", "<Keyboard>/rightArrow", KM);
        Button(ui, "Submit", ("<Keyboard>/enter", KM), ("<Keyboard>/space", KM), ("<Gamepad>/buttonSouth", GP));
        Button(ui, "Cancel", ("<Keyboard>/escape", KM), ("<Gamepad>/buttonEast", GP));
        var point = ui.AddAction("Point", InputActionType.PassThrough, expectedControlLayout: "Vector2");
        point.AddBinding("<Mouse>/position", groups: KM);
        var click = ui.AddAction("Click", InputActionType.PassThrough, expectedControlLayout: "Button");
        click.AddBinding("<Mouse>/leftButton", groups: KM);
        var scroll = ui.AddAction("ScrollWheel", InputActionType.PassThrough, expectedControlLayout: "Vector2");
        scroll.AddBinding("<Mouse>/scroll", groups: KM);
        Button(ui, "Unpause", ("<Keyboard>/escape", KM), ("<Gamepad>/start", GP));

        Directory.CreateDirectory(Dir);
        File.WriteAllText(PathOut, asset.ToJson());
        Object.DestroyImmediate(asset);
        AssetDatabase.ImportAsset(PathOut);
        var loaded = AssetDatabase.LoadAssetAtPath<InputActionAsset>(PathOut);
        return loaded == null ? "import failed" : $"{PathOut}: {loaded.actionMaps.Count} maps, {loaded.controlSchemes.Count} schemes";
    }

    static void Button(InputActionMap map, string name, params (string path, string group)[] bindings)
    {
        var a = map.AddAction(name, InputActionType.Button);
        foreach (var b in bindings) a.AddBinding(b.path, groups: b.group);
    }
}
