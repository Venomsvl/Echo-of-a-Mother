using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Pressing Play always starts the game from the Title scene, whatever scene is open in the editor.
/// Tools > Shrink & Grow > Play From Title toggles it off when you want to test one room on its own.
/// </summary>
[InitializeOnLoad]
public static class PlayFromTitle
{
    const string Key = "ShrinkGrow.PlayFromTitle";
    const string Menu = "Tools/Shrink & Grow/Play From Title";
    const string TitleScene = "Assets/_Game/Scenes/Game/Title.unity";

    static PlayFromTitle()
    {
        EditorApplication.delayCall += Apply;
        // Applied again right as Play is pressed, so it can never be missed after a script reload.
        EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingEditMode) Apply(); };
    }

    static bool Enabled => EditorPrefs.GetBool(Key, true);

    static void Apply()
    {
        EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScene) : null;
        Menu_Validate();
    }

    [MenuItem(Menu)]
    static void Toggle()
    {
        EditorPrefs.SetBool(Key, !Enabled);
        Apply();
    }

    [MenuItem(Menu, true)]
    static bool Menu_Validate()
    {
        UnityEditor.Menu.SetChecked(Menu, Enabled);
        return true;
    }
}
