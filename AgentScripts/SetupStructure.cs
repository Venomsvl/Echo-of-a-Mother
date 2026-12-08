using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-time project structure from the GDD "working together" section. Safe to re-run.
public static class SetupStructure
{
    public static string All()
    {
        var log = new List<string>();
        string[] folders =
        {
            "Assets/_Game/Systems", "Assets/_Game/Systems/Player", "Assets/_Game/Systems/Size", "Assets/_Game/Systems/Tools",
            "Assets/_Game/Systems/Puzzles", "Assets/_Game/Systems/Tinies", "Assets/_Game/Systems/Bosses",
            "Assets/_Game/Systems/Character", "Assets/_Game/Systems/Flow", "Assets/_Game/Systems/UI",
            "Assets/_Game/Environment", "Assets/_Game/Environment/Art", "Assets/_Game/Environment/Materials",
            "Assets/_Game/Environment/Prefabs", "Assets/_Game/Environment/Lighting",
            "Assets/_Game/Audio", "Assets/_Game/Audio/Music", "Assets/_Game/Audio/SFX", "Assets/_Game/Audio/Ambience",
            "Assets/_Game/Characters", "Assets/_Game/Cutscenes", "Assets/_Game/UI",
        };
        foreach (var f in folders)
        {
            if (AssetDatabase.IsValidFolder(f)) continue;
            int cut = f.LastIndexOf('/');
            AssetDatabase.CreateFolder(f.Substring(0, cut), f.Substring(cut + 1));
            log.Add("folder " + f);
        }

        // Tags and layers.
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tm.FindProperty("tags");
        foreach (var tag in new[] { "PuzzleCritical", "Tiny", "GrappleAnchor", "Freezable", "EnergyCore" })
        {
            bool has = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) has = true;
            if (has) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            log.Add("tag " + tag);
        }
        var layers = tm.FindProperty("layers");
        string[] wanted = { "Player", "Tiny", "Interactable", "SmallOnly", "CameraIgnore" };
        int slot = 8;
        foreach (var layer in wanted)
        {
            bool has = false;
            for (int i = 8; i < 32; i++) if (layers.GetArrayElementAtIndex(i).stringValue == layer) has = true;
            if (has) continue;
            while (slot < 32 && !string.IsNullOrEmpty(layers.GetArrayElementAtIndex(slot).stringValue)) slot++;
            if (slot >= 32) break;
            layers.GetArrayElementAtIndex(slot).stringValue = layer;
            log.Add($"layer {slot} {layer}");
        }
        tm.ApplyModifiedPropertiesWithoutUndo();

        // Move existing scenes to their GDD roles.
        Move("Assets/_Game/Scenes/Room02_PillowFort.unity", "Assets/_Game/Scenes/Room04_Env.unity", log);
        Move("Assets/_Game/Scenes/Room01_Bedroom.unity", "Assets/_Game/Scenes/Home_Env.unity", log);

        // Empty scenes for each room: Env (partner) + Gameplay (lead), plus flow scenes.
        var names = new List<string> { "Boot", "Title" };
        for (int r = 1; r <= 4; r++) { names.Add($"Room0{r}_Env"); names.Add($"Room0{r}_Gameplay"); }
        names.Add("Home_Gameplay");
        foreach (var n in names)
        {
            string path = $"Assets/_Game/Scenes/{n}.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null) continue;
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (n.EndsWith("_Env"))
                new GameObject("Environment");
            else
                new GameObject(n.Replace("_", " "));
            EditorSceneManager.SaveScene(s, path);
            log.Add("scene " + path);
        }

        // Build order.
        var order = new List<string> { "Boot", "Title", "Home_Env", "Home_Gameplay" };
        for (int r = 1; r <= 4; r++) { order.Add($"Room0{r}_Env"); order.Add($"Room0{r}_Gameplay"); }
        var list = new List<EditorBuildSettingsScene>();
        foreach (var n in order) list.Add(new EditorBuildSettingsScene($"Assets/_Game/Scenes/{n}.unity", true));
        EditorBuildSettings.scenes = list.ToArray();

        EditorSceneManager.OpenScene("Assets/_Game/Scenes/Room04_Env.unity");
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    static void Move(string from, string to, List<string> log)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(from) == null) return;
        string err = AssetDatabase.MoveAsset(from, to);
        log.Add(string.IsNullOrEmpty(err) ? $"moved {from} -> {to}" : $"move failed {from}: {err}");
    }
}
