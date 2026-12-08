using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the stylized character prefabs from rounded primitives:
/// - ClaraModel: the customizable heroine (5 hairstyles, glasses, lab coat, size device on her belt).
/// - AdamModel: 8-year-old son with his red scarf.
/// - ShadowModel: Clara's silhouette in black (copies the player's chosen look), used giant-sized.
/// - Player: Clara + CharacterController + PlayerController + SizeDevice + feedback.
/// Menu: Tools > Shrink & Grow > Build Characters.
/// </summary>
public static class CharacterBuilder
{
    const string Dir = "Assets/_Game/Characters";
    const string MatDir = "Assets/_Game/Characters/Materials";
    const string Lit = "Universal Render Pipeline/Lit";

    [MenuItem("Tools/Shrink & Grow/Build Characters")]
    public static string BuildAll()
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Dir, "Materials");
        var clara = BuildClara("ClaraModel", false);
        var claraPrefab = Save(clara, $"{Dir}/ClaraModel.prefab");
        var shadow = BuildClara("ShadowModel", true);
        Save(shadow, $"{Dir}/ShadowModel.prefab");
        var adam = BuildAdam();
        Save(adam, $"{Dir}/AdamModel.prefab");
        BuildPlayer(claraPrefab);
        AssetDatabase.SaveAssets();
        return "Built ClaraModel, ShadowModel, AdamModel, Player";
    }

    // ------------------------------------------------------------ Clara
    static GameObject BuildClara(string name, bool shadow)
    {
        var root = new GameObject(name);
        var skin = Mat("Char_Skin", Color.white, 0.35f);
        var hair = Mat("Char_Hair", Color.white, 0.45f);
        var outfit = Mat("Char_Outfit", Color.white, 0.3f);
        var coat = Mat(shadow ? "Char_ShadowCoat" : "Char_LabCoat", shadow ? new Color(0.04f, 0.03f, 0.08f) : new Color(0.96f, 0.96f, 0.98f), 0.35f);
        var pants = Mat(shadow ? "Char_ShadowCoat" : "Char_Pants", shadow ? new Color(0.04f, 0.03f, 0.08f) : new Color(0.16f, 0.17f, 0.25f), 0.3f);
        var shoes = Mat(shadow ? "Char_ShadowCoat" : "Char_Shoes", shadow ? new Color(0.04f, 0.03f, 0.08f) : new Color(0.32f, 0.2f, 0.14f), 0.5f);
        var eyes = shadow ? Glow("Char_ShadowEyes", new Color(0.55f, 0.35f, 1f), 3f) : Mat("Char_Eyes", new Color(0.08f, 0.06f, 0.08f), 0.8f);
        var frame = Mat(shadow ? "Char_ShadowCoat" : "Char_GlassesFrame", shadow ? new Color(0.04f, 0.03f, 0.08f) : new Color(0.12f, 0.1f, 0.12f), 0.7f);
        var device = Glow("Char_DeviceGlow", new Color(0.3f, 0.9f, 1f), 2.5f);
        var deviceCase = Mat("Char_DeviceCase", new Color(0.75f, 0.78f, 0.85f), 0.7f, 0.8f);

        var model = Group("Model", root.transform, Vector3.zero);
        var body = Group("Body", model, new Vector3(0, 0.42f, 0));

        // Legs (pivot at the hip).
        var legL = Group("Leg_L", body, new Vector3(-0.065f, 0f, 0f));
        var legR = Group("Leg_R", body, new Vector3(0.065f, 0f, 0f));
        foreach (var leg in new[] { legL, legR })
        {
            Part("Thigh", PrimitiveType.Capsule, leg, new Vector3(0, -0.17f, 0), new Vector3(0.1f, 0.17f, 0.1f), pants);
            Part("Shoe", PrimitiveType.Capsule, leg, new Vector3(0, -0.385f, 0.03f), new Vector3(0.095f, 0.06f, 0.15f), shoes, new Vector3(90, 0, 0));
        }

        // Torso and hips.
        Part("Hips", PrimitiveType.Capsule, body, new Vector3(0, 0.03f, 0), new Vector3(0.22f, 0.07f, 0.16f), pants, new Vector3(0, 0, 90));
        var torso = Part("Torso", PrimitiveType.Capsule, body, new Vector3(0, 0.2f, 0), new Vector3(0.24f, 0.15f, 0.17f), outfit);
        Part("Belt", PrimitiveType.Cylinder, body, new Vector3(0, 0.08f, 0), new Vector3(0.235f, 0.018f, 0.175f), frame);
        var dev = Part("SizeDevice_Case", PrimitiveType.Cube, body, new Vector3(0.12f, 0.08f, 0.05f), new Vector3(0.07f, 0.06f, 0.05f), deviceCase, new Vector3(0, -25, 0));
        Part("SizeDevice_Core", PrimitiveType.Sphere, dev.transform, new Vector3(0, 0, 0.55f), new Vector3(0.6f, 0.6f, 0.4f), device, Vector3.zero, true);

        // Lab coat (toggle): longer shell over the torso plus tails.
        var labCoat = Group("LabCoat", body, Vector3.zero);
        Part("Coat_Body", PrimitiveType.Capsule, labCoat, new Vector3(0, 0.15f, -0.005f), new Vector3(0.265f, 0.2f, 0.19f), coat);
        Part("Coat_Tail", PrimitiveType.Cube, labCoat, new Vector3(0, -0.06f, -0.03f), new Vector3(0.24f, 0.2f, 0.14f), coat);
        Part("Coat_Collar_L", PrimitiveType.Cube, labCoat, new Vector3(-0.05f, 0.3f, 0.075f), new Vector3(0.06f, 0.09f, 0.02f), coat, new Vector3(0, 0, -20));
        Part("Coat_Collar_R", PrimitiveType.Cube, labCoat, new Vector3(0.05f, 0.3f, 0.075f), new Vector3(0.06f, 0.09f, 0.02f), coat, new Vector3(0, 0, 20));

        // Arms (pivot at the shoulder).
        var armL = Group("Arm_L", body, new Vector3(-0.15f, 0.3f, 0));
        var armR = Group("Arm_R", body, new Vector3(0.15f, 0.3f, 0));
        foreach (var arm in new[] { armL, armR })
        {
            Part("Sleeve", PrimitiveType.Capsule, arm, new Vector3(0, -0.1f, 0), new Vector3(0.075f, 0.11f, 0.075f), outfit);
            var coatSleeve = Part("CoatSleeve", PrimitiveType.Capsule, arm, new Vector3(0, -0.1f, 0), new Vector3(0.085f, 0.115f, 0.085f), coat);
            coatSleeve.transform.SetParent(labCoat, true); // toggles with the coat, but follows the arm below
            coatSleeve.AddComponent<FollowTransform>().target = arm;
            Part("Hand", PrimitiveType.Sphere, arm, new Vector3(0, -0.22f, 0), Vector3.one * 0.06f, skin);
        }

        // Head.
        var head = Group("Head", body, new Vector3(0, 0.39f, 0));
        Part("Neck", PrimitiveType.Cylinder, head, new Vector3(0, -0.03f, 0), new Vector3(0.06f, 0.03f, 0.06f), skin);
        var skull = Part("Skull", PrimitiveType.Sphere, head, new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.215f, 0.2f), skin);
        Part("Eye_L", PrimitiveType.Sphere, head, new Vector3(-0.04f, 0.11f, 0.088f), new Vector3(0.028f, 0.036f, 0.02f), eyes);
        Part("Eye_R", PrimitiveType.Sphere, head, new Vector3(0.04f, 0.11f, 0.088f), new Vector3(0.028f, 0.036f, 0.02f), eyes);
        Part("Nose", PrimitiveType.Sphere, head, new Vector3(0, 0.08f, 0.1f), new Vector3(0.025f, 0.03f, 0.025f), skin);

        // Glasses (toggle).
        var glasses = Group("Glasses", head, Vector3.zero);
        Part("Rim_L", PrimitiveType.Cylinder, glasses, new Vector3(-0.042f, 0.11f, 0.1f), new Vector3(0.055f, 0.004f, 0.055f), frame, new Vector3(90, 0, 0));
        Part("Rim_R", PrimitiveType.Cylinder, glasses, new Vector3(0.042f, 0.11f, 0.1f), new Vector3(0.055f, 0.004f, 0.055f), frame, new Vector3(90, 0, 0));
        Part("Bridge", PrimitiveType.Cube, glasses, new Vector3(0, 0.115f, 0.104f), new Vector3(0.03f, 0.008f, 0.008f), frame);

        // Hairstyles (one active): 0 Bun, 1 Ponytail, 2 Bob, 3 Long, 4 Pixie.
        var styles = new List<GameObject>();
        styles.Add(Hair("Hair_Bun", head, hair, h =>
        {
            Cap(h, hair);
            Part("Bun", PrimitiveType.Sphere, h, new Vector3(0, 0.2f, -0.07f), Vector3.one * 0.1f, hair);
        }));
        styles.Add(Hair("Hair_Ponytail", head, hair, h =>
        {
            Cap(h, hair);
            Part("Tie", PrimitiveType.Sphere, h, new Vector3(0, 0.15f, -0.1f), Vector3.one * 0.05f, hair);
            Part("Tail", PrimitiveType.Capsule, h, new Vector3(0, 0.05f, -0.13f), new Vector3(0.06f, 0.09f, 0.06f), hair, new Vector3(-15, 0, 0));
        }));
        styles.Add(Hair("Hair_Bob", head, hair, h =>
        {
            Cap(h, hair);
            Part("Bob", PrimitiveType.Sphere, h, new Vector3(0, 0.08f, -0.02f), new Vector3(0.235f, 0.2f, 0.215f), hair);
            Part("Fringe", PrimitiveType.Capsule, h, new Vector3(0, 0.17f, 0.07f), new Vector3(0.05f, 0.08f, 0.04f), hair, new Vector3(0, 0, 90));
        }));
        styles.Add(Hair("Hair_Long", head, hair, h =>
        {
            Cap(h, hair);
            Part("Back", PrimitiveType.Capsule, h, new Vector3(0, -0.02f, -0.06f), new Vector3(0.2f, 0.16f, 0.1f), hair);
        }));
        styles.Add(Hair("Hair_Pixie", head, hair, h =>
        {
            Part("Cap", PrimitiveType.Sphere, h, new Vector3(0, 0.14f, -0.01f), new Vector3(0.215f, 0.16f, 0.215f), hair);
            Part("Swoop", PrimitiveType.Capsule, h, new Vector3(0.03f, 0.18f, 0.07f), new Vector3(0.05f, 0.07f, 0.04f), hair, new Vector3(0, 0, 70));
        }));

        // Wire up appearance and animation.
        var app = root.AddComponent<CharacterAppearance>();
        app.shadowVersion = shadow;
        app.skin = Slots(root, skin);
        app.hair = Slots(root, hair);
        app.outfit = Slots(root, outfit);
        app.hairStyles = styles.ToArray();
        app.glasses = glasses.gameObject;
        app.labCoat = labCoat.gameObject;

        var anim = root.AddComponent<ProceduralAnimator>();
        anim.body = body; anim.head = head; anim.armL = armL; anim.armR = armR; anim.legL = legL; anim.legR = legR;
        return root;
    }

    static void Cap(Transform h, Material hair) =>
        Part("Cap", PrimitiveType.Sphere, h, new Vector3(0, 0.13f, -0.012f), new Vector3(0.212f, 0.19f, 0.212f), hair);

    static GameObject Hair(string name, Transform head, Material hair, System.Action<Transform> build)
    {
        var g = Group(name, head, Vector3.zero);
        build(g);
        return g.gameObject;
    }

    // ------------------------------------------------------------ Adam
    static GameObject BuildAdam()
    {
        var root = new GameObject("AdamModel");
        var skin = Mat("Adam_Skin", new Color(0.93f, 0.76f, 0.62f), 0.35f);
        var hair = Mat("Adam_Hair", new Color(0.3f, 0.18f, 0.1f), 0.45f);
        var shirt = Mat("Adam_Shirt", new Color(0.95f, 0.8f, 0.35f), 0.3f);
        var shorts = Mat("Adam_Shorts", new Color(0.25f, 0.4f, 0.7f), 0.3f);
        var scarf = Mat("Adam_RedScarf", new Color(0.85f, 0.12f, 0.12f), 0.3f);
        var eyes = Mat("Char_Eyes", new Color(0.08f, 0.06f, 0.08f), 0.8f);
        var shoes = Mat("Char_Shoes", new Color(0.32f, 0.2f, 0.14f), 0.5f);

        var model = Group("Model", root.transform, Vector3.zero);
        var body = Group("Body", model, new Vector3(0, 0.27f, 0));
        var legL = Group("Leg_L", body, new Vector3(-0.05f, 0, 0));
        var legR = Group("Leg_R", body, new Vector3(0.05f, 0, 0));
        foreach (var leg in new[] { legL, legR })
        {
            Part("Leg", PrimitiveType.Capsule, leg, new Vector3(0, -0.11f, 0), new Vector3(0.08f, 0.11f, 0.08f), skin);
            Part("Shoe", PrimitiveType.Capsule, leg, new Vector3(0, -0.245f, 0.02f), new Vector3(0.08f, 0.045f, 0.12f), shoes, new Vector3(90, 0, 0));
        }
        Part("Shorts", PrimitiveType.Capsule, body, new Vector3(0, 0.02f, 0), new Vector3(0.18f, 0.06f, 0.14f), shorts, new Vector3(0, 0, 90));
        Part("Torso", PrimitiveType.Capsule, body, new Vector3(0, 0.14f, 0), new Vector3(0.19f, 0.11f, 0.14f), shirt);
        var armL = Group("Arm_L", body, new Vector3(-0.115f, 0.21f, 0));
        var armR = Group("Arm_R", body, new Vector3(0.115f, 0.21f, 0));
        foreach (var arm in new[] { armL, armR })
        {
            Part("Arm", PrimitiveType.Capsule, arm, new Vector3(0, -0.07f, 0), new Vector3(0.06f, 0.08f, 0.06f), shirt);
            Part("Hand", PrimitiveType.Sphere, arm, new Vector3(0, -0.16f, 0), Vector3.one * 0.05f, skin);
        }
        var head = Group("Head", body, new Vector3(0, 0.27f, 0));
        Part("Skull", PrimitiveType.Sphere, head, new Vector3(0, 0.1f, 0), new Vector3(0.22f, 0.22f, 0.21f), skin);
        Part("Hair", PrimitiveType.Sphere, head, new Vector3(0, 0.15f, -0.015f), new Vector3(0.225f, 0.17f, 0.22f), hair);
        Part("Eye_L", PrimitiveType.Sphere, head, new Vector3(-0.045f, 0.1f, 0.095f), new Vector3(0.032f, 0.04f, 0.02f), eyes);
        Part("Eye_R", PrimitiveType.Sphere, head, new Vector3(0.045f, 0.1f, 0.095f), new Vector3(0.032f, 0.04f, 0.02f), eyes);
        // The red scarf: the most important prop in the story.
        var scarfG = Group("RedScarf", body, new Vector3(0, 0.25f, 0));
        Part("Wrap", PrimitiveType.Cylinder, scarfG, Vector3.zero, new Vector3(0.17f, 0.03f, 0.15f), scarf);
        Part("Tail", PrimitiveType.Cube, scarfG, new Vector3(0.05f, -0.07f, -0.08f), new Vector3(0.05f, 0.14f, 0.015f), scarf, new Vector3(15, 0, -10));

        var anim = root.AddComponent<ProceduralAnimator>();
        anim.body = body; anim.head = head; anim.armL = armL; anim.armR = armR; anim.legL = legL; anim.legR = legR;
        anim.stepRate = 11f;
        return root;
    }

    // ------------------------------------------------------------ Player
    static void BuildPlayer(GameObject claraPrefab)
    {
        var player = new GameObject("Player");
        player.layer = LayerMask.NameToLayer("Player");
        var cc = player.AddComponent<CharacterController>();
        cc.height = 0.92f; cc.radius = 0.16f; cc.center = new Vector3(0, 0.47f, 0);
        cc.stepOffset = 0.18f; cc.skinWidth = 0.02f; cc.slopeLimit = 50f;
        player.AddComponent<SizeDevice>();
        player.AddComponent<SizeFeedback>();
        var pc = player.AddComponent<PlayerController>();
        var sd = player.GetComponent<SizeDevice>();
        sd.shrinkSound = Clip("Audio/SFX/Generated/Size_Shrink_Zwip");
        sd.growSound = Clip("Audio/SFX/Generated/Size_Grow_Whomp");
        sd.bonkSound = Clip("Audio/SFX/Generated/Size_Blocked_Bonk");
        sd.noEnergySound = Clip("Audio/SFX/Generated/Size_NoEnergy");
        pc.bigLandingSound = Clip("Audio/SFX/Kenney_ImpactSounds/impactSoft_heavy_000");
        pc.jumpSound = Clip("Audio/SFX/Kenney_ImpactSounds/footstep_carpet_000");

        var model = (GameObject)PrefabUtility.InstantiatePrefab(claraPrefab);
        model.transform.SetParent(player.transform, false);
        SetLayer(player, LayerMask.NameToLayer("Player"));

        // Soft personal light so Clara always reads in dark rooms.
        var glow = new GameObject("Glow");
        glow.transform.SetParent(player.transform, false);
        glow.transform.localPosition = new Vector3(0, 1.4f, -0.7f);
        var l = glow.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.88f, 0.75f); l.intensity = 1.2f; l.range = 3f; l.shadows = LightShadows.None;
        glow.AddComponent<ScaleLightWithSize>();

        string path = "Assets/_Game/Prefabs/Player.prefab";
        PrefabUtility.SaveAsPrefabAsset(player, path);
        Object.DestroyImmediate(player);
    }

    // ------------------------------------------------------------ helpers
    static AudioClip Clip(string rel)
    {
        foreach (var ext in new[] { ".wav", ".ogg" })
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Game/{rel}{ext}");
            if (c) return c;
        }
        Debug.LogWarning("Missing clip " + rel);
        return null;
    }

    static GameObject Save(GameObject go, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform c in go.transform) SetLayer(c.gameObject, layer);
    }

    static CharacterAppearance.RendererSlot[] Slots(GameObject root, Material m)
    {
        var list = new List<CharacterAppearance.RendererSlot>();
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial == m) list.Add(new CharacterAppearance.RendererSlot { renderer = r, materialIndex = 0 });
        return list.ToArray();
    }

    static Transform Group(string name, Transform parent, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default, bool noShadow = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        if (noShadow) r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static Material Mat(string name, Color c, float smooth, float metal = 0f)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(Lit)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Glow(string name, Color c, float strength)
    {
        var m = Mat(name, c, 0.5f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * strength);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return m;
    }
}
