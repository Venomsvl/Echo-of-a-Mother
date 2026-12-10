using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Brings a dinosaur from the free "PBR Animated Dinosaurs" pack into the jungle as the boss:
/// picks the most predator-like model, converts its Built-in materials to URP, and builds an
/// Animator Controller from whichever clips the pack ships (idle / walk / run / attack / roar /
/// hurt / die), driven by the Boss script's "Speed" float and triggers.
/// </summary>
public static class DinoKit
{
    const string ControllerPath = "Assets/_Game/Characters/Dino_Boss.controller";
    static readonly string[] Predators = { "rex", "tyranno", "allosaur", "carno", "spino", "raptor", "giga", "dilopho", "utah", "theri", "baryonyx" };

    /// <summary>All dinosaur prefabs/models in the project (anything under a folder or file named like a dinosaur pack).</summary>
    public static List<string> Candidates()
    {
        var paths = AssetDatabase.FindAssets("t:GameObject")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !p.StartsWith("Assets/_Game") && !p.StartsWith("Assets/_Recovery"))
            .Where(p => { var l = p.ToLowerInvariant(); return l.Contains("dino") || l.Contains("ferocious") || Predators.Any(k => System.IO.Path.GetFileName(l).Contains(k)); })
            .ToList();
        return paths;
    }

    public static string Report()
    {
        var c = Candidates();
        var s = c.Count + " candidates\n" + string.Join("\n", c.Take(40));
        var clips = ClipsNear(c.FirstOrDefault() ?? "");
        return s + "\nclips: " + string.Join(", ", clips.Select(x => x.name));
    }

    static List<AnimationClip> ClipsNear(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath)) return new List<AnimationClip>();
        // Search the pack's root folder (two levels up covers Models/Animations layouts).
        var dir = System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/');
        for (int i = 0; i < 2 && dir.Count(ch => ch == '/') > 1; i++) dir = System.IO.Path.GetDirectoryName(dir).Replace('\\', '/');
        var list = new List<AnimationClip>();
        foreach (var g in AssetDatabase.FindAssets("t:AnimationClip", new[] { dir }))
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) list.Add(c);
        return list;
    }

    public static GameObject MakeDinosaur(Transform parent, Vector3 pos, float yaw, out Animator anim, out string displayName)
        => MakeDinosaur(parent, pos, yaw, out anim, out displayName, "Pachycephalasaurus_Green.prefab", 3.6f, ControllerPath);

    /// <param name="prefer">File name the prefab should end with (falls back to the best predator).</param>
    public static GameObject MakeDinosaur(Transform parent, Vector3 pos, float yaw, out Animator anim, out string displayName, string prefer, float height, string controllerPath)
    {
        anim = null; displayName = null;
        var cands = Candidates();
        if (cands.Count == 0) return null;
        // Prefer the named prefab, then prefabs, then predators.
        // The Pachycephalosaurus is the boss: it has Roar, Charge, Headbutt, Hurt and Knocked-out clips.
        string pick = cands.FirstOrDefault(p => p.EndsWith(prefer))
                   ?? cands.OrderByDescending(p => p.EndsWith(".prefab") ? 1 : 0)
                           .ThenByDescending(p => Predators.Any(k => System.IO.Path.GetFileName(p).ToLowerInvariant().Contains(k)) ? 1 : 0)
                           .First();
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(pick);
        if (!src) return null;

        // Pink-proof: convert the pack's materials to URP Lit.
        var packRoot = pick.Substring(0, pick.IndexOf('/', "Assets/".Length) is int k && k > 0 ? k : pick.Length);
        try { AssetStoreImport.ConvertFolder(packRoot); } catch { }

        var g = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = "Dinosaur";
        g.transform.SetParent(parent, false);
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        foreach (var mb in g.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(mb);

        var b = Bounds(g);
        if (b.size.y > 0.01f) g.transform.localScale *= height / b.size.y;
        b = Bounds(g);
        g.transform.position += Vector3.up * (pos.y - b.min.y);

        anim = g.GetComponentInChildren<Animator>();
        if (!anim) anim = g.AddComponent<Animator>();
        if (!anim.avatar)
        {
            var model = AssetDatabase.LoadAllAssetsAtPath(pick).OfType<Avatar>().FirstOrDefault();
            if (model) anim.avatar = model;
        }
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // Clips must come from the same model file as the prefab's skeleton.
        var srcModel = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(src.GetComponentInChildren<Animator>() ? src.GetComponentInChildren<Animator>().gameObject : src) ?? src);
        var clips = AssetDatabase.LoadAllAssetsAtPath(srcModel).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToList();
        if (clips.Count == 0) clips = ClipsNear(pick);
        if (!anim.avatar) anim.avatar = AssetDatabase.LoadAllAssetsAtPath(srcModel).OfType<Avatar>().FirstOrDefault();
        anim.runtimeAnimatorController = BuildController(clips, System.IO.Path.GetFileNameWithoutExtension(pick), controllerPath);
        Debug.Log("[DinoKit] model " + srcModel + " clips " + clips.Count);

        var raw = System.IO.Path.GetFileNameWithoutExtension(pick).Replace("_", " ").Replace("-", " ");
        displayName = raw.ToLowerInvariant().Contains("pachy") ? "SKULLCRUSHER" : Predators.Any(p => raw.ToLowerInvariant().Contains(p)) ? raw.ToUpperInvariant() : "THE BEAST";
        return g;
    }

    static Bounds Bounds(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static AnimatorController BuildController(List<AnimationClip> clips, string model, string path)
    {
        AssetDatabase.DeleteAsset(path);
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        foreach (var t in new[] { "Attack", "Roar", "Hurt", "Die" }) ctl.AddParameter(t, AnimatorControllerParameterType.Trigger);
        var sm = ctl.layers[0].stateMachine;
        string m = model.ToLowerInvariant();
        // Prefer clips that belong to the chosen model when the pack has several dinosaurs.
        AnimationClip Find(params string[] keys)
        {
            // Keys are in priority order; skip root-motion (_RM), single-frame poses and variants.
            bool Ok(string n) => !n.EndsWith("_rm") && !n.EndsWith("_pose") && !n.Contains("charged") && !n.Contains("lose") && !n.Contains("ready");
            foreach (var k in keys)
            {
                var hit = clips.FirstOrDefault(c => { var n = c.name.ToLowerInvariant(); return Ok(n) && n.Contains(k); });
                if (hit) return hit;
            }
            return null;
        }
        var idle = Find("idlea", "idle", "breath", "stand"); var walk = Find("walk"); var run = Find("run", "gallop", "sprint");
        var attack = Find("headbutt", "attack", "bite", "atk", "pounce", "leap", "jump"); var roar = Find("roar", "scream", "call"); var hurt = Find("hurthigh", "hit", "hurt", "damage", "pain"); var die = Find("knockedout", "die", "death", "dead");
        AnimatorState S(string name, AnimationClip clip, Vector3 at) { var s = sm.AddState(name, at); s.motion = clip ?? idle ?? walk; return s; }
        var sIdle = S("Idle", idle, new Vector3(250, 0)); sm.defaultState = sIdle;
        var sWalk = S("Walk", walk ?? run, new Vector3(250, 100));
        var sRun = S("Run", run ?? walk, new Vector3(250, 200));
        void Speed(AnimatorState a, AnimatorState b, AnimatorConditionMode mode, float v) { var t = a.AddTransition(b); t.hasExitTime = false; t.duration = 0.2f; t.AddCondition(mode, v, "Speed"); }
        Speed(sIdle, sWalk, AnimatorConditionMode.Greater, 0.4f); Speed(sWalk, sIdle, AnimatorConditionMode.Less, 0.3f);
        Speed(sWalk, sRun, AnimatorConditionMode.Greater, 6f); Speed(sRun, sWalk, AnimatorConditionMode.Less, 5f);
        foreach (var (name, clip, loopBack) in new[] { ("Attack", attack, true), ("Roar", roar, true), ("Hurt", hurt, true), ("Die", die, false) })
        {
            if (!clip) continue;
            var s = S(name, clip, new Vector3(550, 60 * sm.states.Length));
            var t = sm.AddAnyStateTransition(s); t.hasExitTime = false; t.duration = 0.15f; t.AddCondition(AnimatorConditionMode.If, 0, name); t.canTransitionToSelf = false;
            if (loopBack) { var back = s.AddTransition(sIdle); back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.2f; }
        }
        AssetDatabase.SaveAssets();
        return ctl;
    }
}
