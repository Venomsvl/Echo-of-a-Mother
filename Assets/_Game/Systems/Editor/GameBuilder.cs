using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static BuildKit;

/// <summary>
/// Builds the whole game: character prefabs (Clara from Ch22, the Shadow, Tinies, Adam) and every
/// scene in Game.Flow from the asset packs' environments, with puzzles, bosses, cutscenes and exits.
/// Menu: Tools > Shrink & Grow > Build Game.
/// </summary>
public static class GameBuilder
{
    const string ClaraFbx = "Assets/_Game/Characters/Clara/Clara_Ch22.fbx";
    const string CharDir = "Assets/_Game/Characters";

    // ------------------------------------------------------------ environments (source scenes)
    static readonly Vector3 Lobby = new Vector3(-12.5f, 1f, 0f);
    // The furnished flat upstairs in the Apartment Kit scene: living room, computer desk, kitchen, bedrooms.
    static readonly Vector3 FlatLiving = new Vector3(1.0f, 4.6f, -1.2f);
    static readonly Vector3 FlatDesk = new Vector3(1.8f, 4.1f, -8.1f);
    static readonly Vector3 FlatCouch = new Vector3(2.0f, 4.6f, -3.2f);
    public const string HomeSrc = "Assets/Brick Project Studio/Apartment Kit/Scenes/Scene_01.unity";
    public const string Room1Src = "Assets/Sci-Fi Styled Modular Pack/Example scenes/outpost on desert.unity";
    public static string Room2Src => Find("Main Demo Scene", "Assets", "Scene");
    public const string Room3Src = "Assets/Unity Technologies/The Courtyard/Game/Scene/Courtyard.unity";
    public const string Room4Src = "Assets/_Game/Scenes/Room04_Env.unity";

    [MenuItem("Tools/Shrink & Grow/Build Game")]
    public static string BuildAll()
    {
        var log = new List<string>();
        Run(log, "Characters", BuildCharacters);
        Run(log, "Home", BuildHome);
        Run(log, "Title", BuildTitle);
        Run(log, "Room01", BuildRoom1);
        Run(log, "Room02", BuildRoom2);
        Run(log, "Room03", BuildRoom3);
        Run(log, "Room04", BuildRoom4);
        Run(log, "Ending", BuildEnding);
        SetBuildScenes();
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    public static string BuildOne(string step)
    {
        var log = new List<string>();
        switch (step)
        {
            case "Characters": Run(log, step, BuildCharacters); break;
            case "Home": Run(log, step, BuildHome); break;
            case "Title": Run(log, step, BuildTitle); break;
            case "Room01": Run(log, step, BuildRoom1); break;
            case "Room02": Run(log, step, BuildRoom2); break;
            case "Room03": Run(log, step, BuildRoom3); break;
            case "Room04": Run(log, step, BuildRoom4); break;
            case "Ending": Run(log, step, BuildEnding); break;
        }
        SetBuildScenes();
        return string.Join("\n", log);
    }

    static void Run(List<string> log, string name, Func<string> f)
    {
        try { log.Add(name + ": " + f()); }
        catch (Exception e) { log.Add(name + ": FAILED " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace.Split('\n').FirstOrDefault()); }
    }

    // ============================================================ characters
    public static string BuildCharacters()
    {
        var controller = Load<RuntimeAnimatorController>("StarterAssetsThirdPerson");
        // Clara: Ch22 as a humanoid.
        var mi = (ModelImporter)AssetImporter.GetAtPath(ClaraFbx);
        if (mi.animationType != ModelImporterAnimationType.Human)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.SaveAndReimport();
        }
        var steps = Enumerable.Range(0, 5).Select(i => Clip("footstep_carpet_00" + i)).Where(c => c).ToArray();
        var land = Clip("impactSoft_medium_000");

        // Clara is the Ch22 model exactly as supplied (her own textures, clothes and face).
        var claraModel = AssetDatabase.LoadAssetAtPath<GameObject>(ClaraFbx);
        var clara = MakeHumanoid(claraModel, "ClaraHuman", 1.72f, controller, steps, land);
        clara.AddComponent<ClaraLook>();
        clara.AddComponent<CrawlPose>(); // only does anything under a PlayerController
        var claraPrefab = PrefabUtility.SaveAsPrefabAsset(clara, $"{CharDir}/ClaraHuman.prefab");
        UnityEngine.Object.DestroyImmediate(clara);

        var shadow = MakeHumanoid(claraModel, "ShadowHuman", 1.72f, controller, steps, land);
        shadow.AddComponent<ClaraLook>().shadowVersion = true;
        var anim = shadow.GetComponent<Animator>();
        var head = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
        var eyeMat = Mat("Shadow_Eyes", Color.black, 0.5f, 0f, new Color(0.7f, 0.4f, 1f) * 6f);
        if (head)
        {
            foreach (var x in new[] { -0.032f, 0.032f })
            {
                var e = Prim(PrimitiveType.Sphere, "Eye", head, head.TransformPoint(new Vector3(x, 0.07f, 0.09f) / head.lossyScale.y * shadow.transform.lossyScale.y), Vector3.one * 0.022f, eyeMat, false);
                e.transform.SetParent(head, true);
            }
            var l = PointLight(head, head.position + head.forward * 0.3f, new Color(0.6f, 0.35f, 1f), 2f, 2f);
            l.transform.SetParent(head, true);
        }
        PrefabUtility.SaveAsPrefabAsset(shadow, $"{CharDir}/ShadowHuman.prefab");
        UnityEngine.Object.DestroyImmediate(shadow);

        // Tinies and Adam from Battle Royale Duo (polyart), driven by the same animator.
        string br = "Assets/BattleRoyaleDuoPAPBR/Prefab/Character/";
        foreach (var mesh in new[] { "Assets/BattleRoyaleDuoPAPBR/Mesh/DefaultCharacterMeshPolyart.fbx", "Assets/BattleRoyaleDuoPAPBR/Mesh/DefaultCharacterMeshPBR.fbx" })
        {
            var bi = AssetImporter.GetAtPath(mesh) as ModelImporter;
            if (bi && bi.animationType != ModelImporterAnimationType.Human) { bi.animationType = ModelImporterAnimationType.Human; bi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; bi.SaveAndReimport(); }
        }
        var chatter = Clip("Tiny_Chatter");
        int made = 0;
        foreach (var (src, name, tint) in new[] {
            ("DefaultFemalePolyart", "TinyA", new Color(0.55f, 0.85f, 1f)),
            ("DefaultMalePolyart", "TinyB", new Color(1f, 0.85f, 0.55f)),
            ("DefaultMalePolyart", "AdamKid", Color.white) })
        {
            // Adam is the RigModels little boy (rigged by CharacterRigger, used as supplied); the Tinies stay polyart.
            if (name == "AdamKid" && !AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRigger.BoyPrefab)) CharacterRigger.RigLittleBoy();
            var p = name == "AdamKid" ? AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRigger.BoyPrefab) ?? AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRigger.AdamPrefab) ?? AssetDatabase.LoadAssetAtPath<GameObject>(br + src + ".prefab")
                                      : AssetDatabase.LoadAssetAtPath<GameObject>(br + src + ".prefab");
            if (!p) continue;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            g.name = name;
            foreach (var w in g.GetComponentsInChildren<Transform>(true).Where(t => t.name.ToLower().Contains("rifle") || t.name.ToLower().Contains("pistol") || t.name.ToLower().Contains("weapon")).ToArray())
                if (w) UnityEngine.Object.DestroyImmediate(w.gameObject);
            var a = g.GetComponentInChildren<Animator>();
            if (a) { a.runtimeAnimatorController = controller; a.applyRootMotion = false; }
            var drv = (a ? a.gameObject : g).AddComponent<HumanoidAnimDriver>();
            drv.footsteps = steps; drv.footstepVolume = 0.15f;
            Normalize(g, name == "AdamKid" ? 1.25f : 1.7f);
            if (name == "AdamKid") { } // Adam is used exactly as supplied: no scarf, no painted-on face.
            else
            {
                foreach (var r in g.GetComponentsInChildren<Renderer>())
                {
                    var mpb = new MaterialPropertyBlock();
                    mpb.SetColor("_BaseColor", tint);
                    r.SetPropertyBlock(mpb);
                }
            }
            PrefabUtility.SaveAsPrefabAsset(g, $"{CharDir}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(g);
            made++;
        }

        BuildPlayerPrefab(claraPrefab);
        return $"Clara, Shadow, {made} Tiny/Adam prefabs, Player rebuilt (controller {(controller ? "ok" : "MISSING")})";
    }

    static GameObject MakeHumanoid(GameObject model, string name, float height, RuntimeAnimatorController controller, AudioClip[] steps, AudioClip land)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(model);
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = name;
        var a = g.GetComponent<Animator>(); if (!a) a = g.AddComponent<Animator>();
        a.runtimeAnimatorController = controller;
        a.applyRootMotion = false;
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var d = g.AddComponent<HumanoidAnimDriver>();
        d.footsteps = steps; d.landSound = land;
        Normalize(g, height);
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.updateWhenOffscreen = true; }
        return g;
    }

    static void Normalize(GameObject g, float height)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (b.size.y > 0.01f) g.transform.localScale *= height / b.size.y;
    }

    /// <summary>
    /// The boy sculpt has a smooth face, so paint one on: eyes with highlights, brows and a mouth,
    /// placed on the head surface (raycast against the baked mesh) and parented to the head bone.
    /// </summary>
    static void AddFace(GameObject g)
    {
        var a = g.GetComponentInChildren<Animator>();
        var smr = g.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!a || !a.isHuman || !smr) return;
        var head = a.GetBoneTransform(HumanBodyBones.Head);
        var neck = a.GetBoneTransform(HumanBodyBones.Neck) ?? head;
        if (!head) return;
        var baked = new Mesh(); smr.BakeMesh(baked, true);
        var m = smr.transform.localToWorldMatrix;
        var wv = baked.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
        float neckY = neck.position.y;
        var headPts = wv.Where(p => p.y > neckY + 0.01f * g.transform.lossyScale.y).ToList();
        if (headPts.Count < 10) return;
        var hb = new Bounds(headPts[0], Vector3.zero); foreach (var p in headPts) hb.Encapsulate(p);
        float hh = hb.max.y - neckY, hw = hb.size.x;
        var fwd = g.transform.forward; var right = g.transform.right;

        // Temporary collider on the baked head surface for raycasts.
        var col = new GameObject("_faceProbe");
        var probe = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = wv, triangles = baked.triangles };
        var mc = col.AddComponent<MeshCollider>(); mc.sharedMesh = probe;
        Physics.SyncTransforms();
        bool Surface(float x, float y, out Vector3 pt, out Vector3 n)
        {
            var origin = new Vector3(hb.center.x, 0, hb.center.z) + right * x + Vector3.up * y + fwd * (hb.extents.z + 1f);
            if (mc.Raycast(new Ray(origin, -fwd), out var hit, 5f)) { pt = hit.point; n = hit.normal; return true; }
            pt = origin; n = fwd; return false;
        }
        var eyeMat = Mat("Adam_Eye", new Color(0.08f, 0.06f, 0.07f), 0.85f);
        var shine = Mat("Adam_EyeShine", Color.white, 0.9f, 0f, Color.white * 1.5f);
        var browMat = Mat("Adam_Brow", new Color(0.25f, 0.14f, 0.07f), 0.2f);
        var mouthMat = Mat("Adam_Mouth", new Color(0.55f, 0.22f, 0.22f), 0.4f);
        var face = new GameObject("Face").transform;
        face.SetParent(head, true);
        void Part(PrimitiveType t, string name, Vector3 pos, Vector3 normal, Vector3 size, Material mat, float roll = 0f)
        {
            var p = GameObject.CreatePrimitive(t);
            UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
            p.name = name;
            p.transform.SetPositionAndRotation(pos + normal * size.z * 0.3f, Quaternion.LookRotation(normal, Vector3.up) * Quaternion.Euler(0, 0, roll));
            p.transform.localScale = size;
            p.GetComponent<Renderer>().sharedMaterial = mat;
            p.transform.SetParent(face, true);
        }
        float eyeY = neckY + hh * 0.40f, eyeX = hw * 0.17f;
        foreach (var side in new[] { -1f, 1f })
        {
            if (!Surface(side * eyeX, eyeY, out var ep, out var en)) continue;
            Part(PrimitiveType.Sphere, "Eye", ep, en, new Vector3(hw * 0.1f, hw * 0.14f, hw * 0.04f), eyeMat);
            Part(PrimitiveType.Sphere, "Shine", ep + Vector3.up * hw * 0.03f + right * side * -hw * 0.015f + en * hw * 0.012f, en, new Vector3(hw * 0.035f, hw * 0.035f, hw * 0.015f), shine);
            if (Surface(side * eyeX, eyeY + hh * 0.13f, out var bp, out var bn))
                Part(PrimitiveType.Cube, "Brow", bp, bn, new Vector3(hw * 0.13f, hw * 0.025f, hw * 0.02f), browMat, side * -8f);
        }
        if (Surface(0f, neckY + hh * 0.2f, out var mp, out var mn))
            Part(PrimitiveType.Sphere, "Mouth", mp, mn, new Vector3(hw * 0.1f, hw * 0.03f, hw * 0.02f), mouthMat);
        UnityEngine.Object.DestroyImmediate(col);
        UnityEngine.Object.DestroyImmediate(baked);
    }

    static void AddScarf(GameObject g)
    {
        var a = g.GetComponentInChildren<Animator>();
        var neck = a && a.isHuman ? (a.GetBoneTransform(HumanBodyBones.Neck) ?? a.GetBoneTransform(HumanBodyBones.UpperChest)) : null;
        if (!neck) return;
        var red = Mat("Adam_RedScarf", new Color(0.85f, 0.1f, 0.12f), 0.3f);
        float s = g.transform.lossyScale.y;
        var wrap = Prim(PrimitiveType.Cylinder, "RedScarf", neck, neck.position, new Vector3(0.16f, 0.035f, 0.15f) * s / 1f, red, false);
        wrap.transform.SetParent(neck, true);
        var tail = Prim(PrimitiveType.Cube, "ScarfTail", neck, neck.position - g.transform.forward * 0.08f * s + Vector3.down * 0.08f * s, new Vector3(0.05f, 0.16f, 0.015f) * s, red, false, new Vector3(15, g.transform.eulerAngles.y, 0));
        tail.transform.SetParent(neck, true);
    }

    static void BuildPlayerPrefab(GameObject claraPrefab)
    {
        var player = new GameObject("Player");
        player.layer = LayerMask.NameToLayer("Player");
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.72f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.88f, 0);
        cc.stepOffset = 0.35f; cc.skinWidth = 0.03f; cc.slopeLimit = 50f;
        var sd = player.AddComponent<SizeDevice>();
        player.AddComponent<SizeFeedback>();
        var pc = player.AddComponent<PlayerController>();
        pc.small = new PlayerController.SizeTuning { walkSpeed = 1.6f, sprintSpeed = 2.8f, jumpHeight = 0.5f, gravity = -14f };
        pc.normal = new PlayerController.SizeTuning { walkSpeed = 3.2f, sprintSpeed = 6f, jumpHeight = 1.3f, gravity = -22f };
        pc.big = new PlayerController.SizeTuning { walkSpeed = 5f, sprintSpeed = 8f, jumpHeight = 3.4f, gravity = -30f };
        sd.shrinkSound = Clip("Size_Shrink_Zwip");
        sd.growSound = Clip("Size_Grow_Whomp");
        sd.bonkSound = Clip("Size_Blocked_Bonk");
        sd.noEnergySound = Clip("Size_NoEnergy");
        pc.bigLandingSound = Clip("impactSoft_heavy_000");
        pc.jumpSound = Clip("footstep_carpet_000");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(claraPrefab);
        model.transform.SetParent(player.transform, false);
        var fx = player.AddComponent<SizeChangeFX>();
        fx.ghostMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/SilverShader/Ghost Shader/Example Material/Ghost Shader without texture.mat");
        fx.burstEffect = AssetDatabase.LoadAssetAtPath<GameObject>(Find("Sparks explode blue", "Assets", "Prefab") ?? "");
        var glow = new GameObject("Glow");
        glow.transform.SetParent(player.transform, false);
        glow.transform.localPosition = new Vector3(0, 2.2f, -1f);
        var l = glow.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.9f, 0.8f); l.intensity = 0.8f; l.range = 4f; l.shadows = LightShadows.None;
        glow.AddComponent<ScaleLightWithSize>();
        SetLayer(player, LayerMask.NameToLayer("Player"));
        PrefabUtility.SaveAsPrefabAsset(player, "Assets/_Game/Prefabs/Player.prefab");
        UnityEngine.Object.DestroyImmediate(player);
    }

    static void SetLayer(GameObject go, int layer) { go.layer = layer; foreach (Transform c in go.transform) SetLayer(c.gameObject, layer); }

    // ============================================================ shared room pieces
    class Room
    {
        public Transform root;
        public GameObject player;
        public Camera cam;
        public Vector3 spawn;
        public float yaw;
        public List<Vector3> open = new List<Vector3>();
        public RoomDirector director;
        public Vector3 Fwd => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        public Vector3 Right => Quaternion.Euler(0, yaw, 0) * Vector3.right;
    }

    static Room Begin(string src, string name, float searchRadius = 22f, Vector3? spawnOverride = null, float? yawOverride = null, bool deviceEnabled = true)
    {
        FromEnvironment(src, name);
        var demoSpawn = StripDemo(out float yaw);
        AddColliders();
        var r = new Room { root = Group("_Gameplay") };
        var b = WorldBounds();
        Vector3 guess = spawnOverride ?? demoSpawn ?? b.center;
        if (!Ground(guess, out var g, 1.2f, 60f) && !Ground(new Vector3(guess.x, b.max.y + 5, guess.z), out g, 0f, 200f)) g = guess;
        r.yaw = yawOverride ?? yaw;
        r.open = OpenPoints(g, searchRadius, 1.5f, 2.6f, 0.45f, 1.2f);
        // Never start Clara under a shelf or container: she has to be able to grow where she lands.
        if (!Headroom(g, 2.4f))
        {
            var clear = r.open.Where(p => Headroom(p, 2.4f)).OrderBy(p => (p - g).sqrMagnitude).ToList();
            if (clear.Count > 0) g = clear[0];
        }
        r.spawn = g;
        r.player = AddPlayer(g, r.yaw, out r.cam);
        r.director = r.root.gameObject.AddComponent<RoomDirector>();
        r.director.deviceAtStart = deviceEnabled;
        return r;
    }

    static bool Headroom(Vector3 feet, float height)
    {
        Physics.SyncTransforms();
        const float rad = 0.35f;
        return !Physics.CheckCapsule(feet + Vector3.up * (rad + 0.1f), feet + Vector3.up * (height - rad), rad, ~0, QueryTriggerInteraction.Ignore);
    }

    static Vector3 Near(Room r, Vector3 want)
    {
        if (r.open.Count == 0) return Ground(want, out var g) ? g : want;
        return r.open.OrderBy(p => (p - want).sqrMagnitude).First();
    }

    static Vector3 Ahead(Room r, float dist, float side = 0f) => Near(r, r.spawn + r.Fwd * dist + r.Right * side);

    static ExitPortal AddPortal(Room r, Vector3 pos)
    {
        var portal = Group("ExitPortal", r.root);
        portal.position = pos;
        var fx = Spawn(Find("Portal blue", "Assets", "Prefab") ?? "", portal, pos + Vector3.up * 1.2f, 0, 1.6f);
        if (!fx)
        {
            var ring = Prim(PrimitiveType.Cylinder, "Ring", portal, pos + Vector3.up * 1.3f, new Vector3(2.2f, 0.05f, 2.2f), Mat("Portal_Glow", Color.black, 0.5f, 0, new Color(0.3f, 0.8f, 1f) * 4f), false, new Vector3(90, r.yaw, 0));
        }
        PointLight(portal, pos + Vector3.up * 1.4f, new Color(0.4f, 0.8f, 1f), 4f, 8f);
        var ep = portal.gameObject.AddComponent<ExitPortal>();
        ep.whoosh = Clip("Portal_Whoosh");
        r.director.exit = ep;
        return ep;
    }

    /// <summary>Joins a room to the journey: Clara arrives out of a portal, and when the room is cleared
    /// the Shadow appears, walks into the exit portal ahead of her and vanishes.</summary>
    static void Connect(Room r, string exitHint, bool glimpse = true)
    {
        r.director.arrivalEffect = AssetDatabase.LoadAssetAtPath<GameObject>(Find("Portal blue", "Assets", "Prefab") ?? "");
        r.director.arrivalSound = Clip("Portal_Whoosh");
        r.director.exitHint = exitHint;
        if (!glimpse || !r.director.exit) return;
        var portal = r.director.exit.transform;
        var start = Near(r, portal.position - r.Fwd * 7f + r.Right * 2.5f);
        var look = portal.position - start; look.y = 0;
        var s = AddCharacter(r, "ShadowHuman", start, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : r.Fwd).eulerAngles.y, 1.3f);
        if (!s) return;
        s.name = "ShadowGlimpse";
        var g = s.AddComponent<ShadowGlimpse>();
        g.portal = portal;
        g.vanishSound = Clip("Portal_Whoosh");
        s.SetActive(false);
        r.director.shadowGlimpse = g;
    }

    static void AddEnergyCores(Room r, int count)
    {
        var gem = Find("4SideDiamond", "Assets", "Prefab");
        var picks = Spread(r.open, count, r.spawn, 5f);
        var glow = Mat("Core_Glow", new Color(0.3f, 0.9f, 1f), 0.9f, 0f, new Color(0.2f, 0.8f, 1f) * 3f);
        foreach (var p in picks)
        {
            GameObject g = gem != null ? Spawn(gem, r.root, p + Vector3.up * 0.8f, 0, 1f) : Prim(PrimitiveType.Sphere, "Core", r.root, p + Vector3.up * 0.8f, Vector3.one * 0.3f, glow, false);
            if (!g) continue;
            g.name = "EnergyCore";
            Normalize(g, 0.45f);
            foreach (var rend in g.GetComponentsInChildren<Renderer>()) rend.sharedMaterial = glow;
            foreach (var c in g.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (var an in g.GetComponentsInChildren<Animator>()) UnityEngine.Object.DestroyImmediate(an);
            g.AddComponent<EnergyCore>().pickupSound = Clip("Energy_Pickup");
            PointLight(g.transform, g.transform.position, new Color(0.3f, 0.9f, 1f), 1.5f, 2.5f).transform.SetParent(g.transform, true);
        }
    }

    static void AddTinies(Room r, int count, Vector3 around)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharDir}/TinyA.prefab");
        var b = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharDir}/TinyB.prefab");
        if (!a && !b) return;
        var vents = r.root.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Vent").Select(x => x.position).ToList();
        var pts = r.open.Where(p => (p - around).magnitude < 9f && (p - r.spawn).magnitude > 3f && vents.All(v => (p - v).magnitude > 3.2f)).OrderBy(_ => UnityEngine.Random.value).Take(count).ToList();
        var chatter = Clip("Tiny_Chatter");
        int i = 0;
        foreach (var p in pts)
        {
            var prefab = (i++ % 2 == 0 ? a : b) ?? a ?? b;
            var t = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            t.transform.SetParent(r.root, true);
            t.transform.position = p;
            t.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);
            t.transform.localScale = prefab.transform.localScale * 0.17f;
            var tiny = t.AddComponent<Tiny>();
            tiny.chatter = chatter;
            SetLayer(t, LayerMask.NameToLayer("Tiny"));
        }
    }

    /// <summary>A weak point dressed as a real prop instead of a floating crystal:
    /// "pylon" (lab power pylon), "tree" (dead jungle tree that topples), "blocks" (toy-block tower that topples).</summary>
    static SmashNode AddProp(Room r, Vector3 pos, string name, string style, Vector3 toward)
    {
        var root = Group(name, r.root);
        root.position = pos;
        var visual = Group("Visual", root);
        visual.position = pos;
        var face = toward - pos; face.y = 0;
        var yaw = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face).eulerAngles.y : 0f;
        GameObject glow = null;
        if (style == "pylon")
        {
            var metal = Mat("Pylon_Metal", new Color(0.32f, 0.35f, 0.4f), 0.75f, 0.85f);
            var dark = Mat("Pylon_Dark", new Color(0.12f, 0.13f, 0.15f), 0.6f, 0.7f);
            var coil = Mat("Pylon_Coil", new Color(0.1f, 0.25f, 0.3f), 0.9f, 0.2f, new Color(0.3f, 0.85f, 1f) * 3f);
            Prim(PrimitiveType.Cube, "Base", root, pos + Vector3.up * 0.15f, new Vector3(1.4f, 0.3f, 1.4f), dark, true, new Vector3(0, yaw, 0));
            Prim(PrimitiveType.Cylinder, "Column", visual, pos + Vector3.up * 1.5f, new Vector3(0.45f, 1.2f, 0.45f), metal, true);
            var g = Group("Glow", visual); glow = g.gameObject;
            for (int i = 0; i < 3; i++)
                Prim(PrimitiveType.Cylinder, "Coil", g, pos + Vector3.up * (0.9f + i * 0.65f), new Vector3(0.85f, 0.07f, 0.85f), coil, false);
            Prim(PrimitiveType.Sphere, "Cap", g, pos + Vector3.up * 2.85f, Vector3.one * 0.55f, coil, false);
            PointLight(g, pos + Vector3.up * 2.4f, new Color(0.35f, 0.85f, 1f), 2.5f, 5f);
        }
        else if (style == "tree")
        {
            var bark = Mat("DeadTree_Bark", new Color(0.33f, 0.29f, 0.25f), 0.15f);
            Prim(PrimitiveType.Cylinder, "Trunk", visual, pos + Vector3.up * 2.4f, new Vector3(0.75f, 2.4f, 0.75f), bark, false);
            Prim(PrimitiveType.Cylinder, "Branch", visual, pos + new Vector3(0.6f, 3.6f, 0f), new Vector3(0.25f, 0.9f, 0.25f), bark, false, new Vector3(0, yaw, -40));
            Prim(PrimitiveType.Cylinder, "Branch", visual, pos + new Vector3(-0.5f, 4.2f, 0.2f), new Vector3(0.2f, 0.7f, 0.2f), bark, false, new Vector3(0, yaw, 35));
            var stump = Spawn(Find("Stump", "Assets/Proxy Games", "Prefab") ?? "", root, pos, yaw, 1.4f);
            if (stump) foreach (var c in stump.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            // A collider on the standing trunk only (removed when it falls, so it can't trap Clara).
            var col = Prim(PrimitiveType.Cylinder, "TrunkCollider", root, pos + Vector3.up * 2.4f, new Vector3(0.75f, 2.4f, 0.75f), bark, true);
            col.GetComponent<Renderer>().enabled = false;
            glow = col.gameObject;
        }
        else // "blocks"
        {
            var cols = new[] { new Color(0.85f, 0.25f, 0.2f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.8f, 0.25f), new Color(0.3f, 0.7f, 0.35f) };
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Cube, "Block", visual, pos + Vector3.up * (0.45f + i * 0.9f), Vector3.one * (0.9f - i * 0.06f), Mat("ToyBlock_" + i, cols[i], 0.35f), false, new Vector3(0, yaw + i * 17f, 0));
            var col = Prim(PrimitiveType.Cube, "TowerCollider", root, pos + Vector3.up * 1.8f, new Vector3(0.9f, 3.6f, 0.9f), Mat("ToyBlock_0", cols[0], 0.35f), true, new Vector3(0, yaw, 0));
            col.GetComponent<Renderer>().enabled = false;
            glow = col.gameObject;
        }
        var node = root.gameObject.AddComponent<SmashNode>();
        node.visual = visual.gameObject;
        node.spinVisual = false;
        node.topple = style != "pylon";
        node.toppleToward = toward;
        node.idleGlow = glow;
        node.radius = 2.6f;
        node.bigOnly = style != "pylon";
        if (style == "pylon") node.holdToSmash = 2f; // the lab is too low to grow in: hold to overload instead
        node.breakEffect = style == "pylon" ? AssetDatabase.LoadAssetAtPath<GameObject>(Find("Lightning", "Assets/Hovl Studio", "Prefab") ?? Find("Explosion", "Assets/Hovl Studio", "Prefab") ?? "") : null;
        node.smashSound = style == "pylon" ? (Clip("explosionCrunch_000") ?? Clip("impactPlate_heavy_000")) : (Clip("impactPlank_medium_000") ?? Clip("impactSoft_heavy_000"));
        return node;
    }

    /// <summary>The end-of-room reward as an object in the world (hidden until the room is cleared).</summary>
    static ToolPickup AddReward(Room r, string kind, Transform dropFrom)
    {
        var root = Group("Reward_" + kind, r.root);
        root.position = dropFrom ? dropFrom.position : r.spawn;
        var p = root.position;
        if (kind == "Stasis")
        {
            var metal = Mat("Stasis_Metal", new Color(0.28f, 0.3f, 0.35f), 0.7f, 0.85f);
            Prim(PrimitiveType.Cylinder, "Barrel", root, p, new Vector3(0.22f, 0.32f, 0.22f), metal, false, new Vector3(90, 0, 0));
            Prim(PrimitiveType.Sphere, "Core", root, p + Vector3.up * 0.08f, Vector3.one * 0.26f, Mat("Stasis_Core", new Color(1f, 0.6f, 0.15f), 0.9f, 0f, new Color(1f, 0.55f, 0.1f) * 4f), false);
            Prim(PrimitiveType.Cylinder, "Lens", root, p + new Vector3(0, 0, 0.34f), new Vector3(0.16f, 0.02f, 0.16f), Mat("Stasis_Core", new Color(1f, 0.6f, 0.15f), 0.9f, 0f, new Color(1f, 0.55f, 0.1f) * 4f), false, new Vector3(90, 0, 0));
            PointLight(root, p + Vector3.up * 0.5f, new Color(1f, 0.65f, 0.2f), 3f, 4f);
        }
        else if (kind == "Shoe")
        {
            var blue = Mat("Adam_Sneaker", new Color(0.15f, 0.35f, 0.85f), 0.3f);
            var white = Mat("Sneaker_Sole", new Color(0.95f, 0.95f, 0.95f), 0.2f);
            Prim(PrimitiveType.Cube, "Sole", root, p + Vector3.down * 0.06f, new Vector3(0.12f, 0.04f, 0.3f), white, false);
            Prim(PrimitiveType.Capsule, "Upper", root, p, new Vector3(0.12f, 0.14f, 0.12f), blue, false, new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cube, "Ankle", root, p + new Vector3(0, 0.06f, -0.08f), new Vector3(0.11f, 0.1f, 0.1f), blue, false);
            PointLight(root, p + Vector3.up * 0.4f, new Color(0.6f, 0.75f, 1f), 2f, 3f);
        }
        else if (kind == "Glove")
        {
            var metal = Mat("Glove_Metal", new Color(0.3f, 0.32f, 0.38f), 0.7f, 0.8f);
            var glow = Mat("Glove_Glow", Color.black, 0.9f, 0f, new Color(0.35f, 0.9f, 1f) * 4f);
            Prim(PrimitiveType.Cube, "Palm", root, p, new Vector3(0.36f, 0.12f, 0.4f), metal, false);
            for (int i = 0; i < 4; i++) Prim(PrimitiveType.Cube, "Finger", root, p + new Vector3(-0.13f + i * 0.087f, 0f, 0.3f), new Vector3(0.06f, 0.07f, 0.2f), metal, false);
            Prim(PrimitiveType.Cube, "Thumb", root, p + new Vector3(0.22f, 0f, 0.08f), new Vector3(0.07f, 0.07f, 0.16f), metal, false, new Vector3(0, 35, 0));
            Prim(PrimitiveType.Cylinder, "Reel", root, p + new Vector3(0, 0.1f, -0.05f), new Vector3(0.22f, 0.05f, 0.22f), glow, false);
            Prim(PrimitiveType.Cylinder, "Cuff", root, p + new Vector3(0, 0, -0.27f), new Vector3(0.3f, 0.08f, 0.3f), metal, false, new Vector3(90, 0, 0));
            PointLight(root, p + Vector3.up * 0.5f, new Color(0.35f, 0.9f, 1f), 3f, 4f);
        }
        else if (kind == "Amber")
        {
            Prim(PrimitiveType.Sphere, "Amber", root, p, new Vector3(0.38f, 0.55f, 0.38f), Mat("Chrono_Amber", new Color(1f, 0.55f, 0.1f), 0.9f, 0f, new Color(1f, 0.5f, 0.08f) * 3f), false);
            Prim(PrimitiveType.Sphere, "Insect", root, p + Vector3.up * 0.05f, new Vector3(0.08f, 0.12f, 0.05f), Mat("Amber_Insect", new Color(0.15f, 0.08f, 0.03f), 0.3f), false);
            PointLight(root, p + Vector3.up * 0.4f, new Color(1f, 0.6f, 0.15f), 3f, 4f);
        }
        else // toy robot
        {
            var tin = Mat("ToyRobot_Tin", new Color(0.7f, 0.72f, 0.78f), 0.6f, 0.7f);
            var red = Mat("Adam_RedScarf", new Color(0.85f, 0.1f, 0.12f), 0.3f);
            Prim(PrimitiveType.Cube, "Body", root, p, new Vector3(0.22f, 0.26f, 0.16f), tin, false);
            Prim(PrimitiveType.Cube, "Head", root, p + Vector3.up * 0.2f, new Vector3(0.16f, 0.13f, 0.14f), tin, false);
            Prim(PrimitiveType.Cylinder, "Scarf", root, p + Vector3.up * 0.13f, new Vector3(0.2f, 0.02f, 0.2f), red, false);
            Prim(PrimitiveType.Sphere, "Antenna", root, p + Vector3.up * 0.33f, Vector3.one * 0.05f, Mat("Device_Core", Color.black, 0.9f, 0f, new Color(0.3f, 0.9f, 1f) * 5f), false);
            PointLight(root, p + Vector3.up * 0.4f, new Color(1f, 0.85f, 0.6f), 2f, 3f);
        }
        var pick = root.gameObject.AddComponent<ToolPickup>();
        pick.dropFrom = dropFrom;
        pick.sound = Clip("Energy_Pickup");
        pick.tool = kind == "Stasis" || kind == "Amber" ? Tool.Freeze : Tool.None;
        pick.findHint = kind == "Stasis" ? "Warden-7's stasis emitter rolled out of the wreck, still glowing. Go and pick it up!"
                      : kind == "Shoe" ? "Something small and blue lies where the beast fell. Go and pick it up."
                      : kind == "Glove" ? "Warden-7's tow cable glints in the wreck. Pick it up: it would make a perfect grapple!"
                      : kind == "Amber" ? "Something golden glows where the beast fell. Go and pick it up."
                      : "He dropped something. Go and pick it up.";
        pick.pickupText = kind == "Shoe" ? "One of Adam's sneakers, the blue ones with the untied laces. He was HERE." : kind == "Robot" ? "Adam's toy robot, with the little red scarf he painted on it. She keeps it close." : "";
        root.gameObject.SetActive(false);
        return pick;
    }

    /// <summary>A sliding door on the lab's outer wall: finds a wall with open ground (the backdrop plane)
    /// and room for a yard behind it, as close to <paramref name="near"/> as possible.</summary>
    static AirlockDoor AddAirlock(Room r, List<Vector3> pts, Vector3 near, out Transform outside, out Vector3 outDir)
    {
        Physics.SyncTransforms();
        const QueryTriggerInteraction IG = QueryTriggerInteraction.Ignore;
        bool OnPlane(Vector3 q, out Vector3 g)
        {
            g = q;
            if (!Physics.Raycast(q + Vector3.up * 2f, Vector3.down, out var h, 4f, ~0, IG) || h.collider.name != "Plane") return false;
            g = h.point; return true;
        }
        bool YardClear(Vector3 q, Vector3 f)
        {
            var right = Vector3.Cross(Vector3.up, f);
            foreach (var s in new[] { -6.8f, -3.4f, 0f, 3.4f, 6.8f })
                foreach (var y in new[] { 0.5f, 3f, 7f })
                    if (Physics.Raycast(q + right * s + Vector3.up * y, f, 20f, ~0, IG)) return false;
            return OnPlane(q + f * 18f, out _) && OnPlane(q + f * 10f + right * 6.5f, out _) && OnPlane(q + f * 10f - right * 6.5f, out _);
        }
        float best = float.MaxValue; Vector3 bDoor = Vector3.zero, bOut = Vector3.zero, bDir = r.Fwd, bFace = Vector3.zero; bool found = false;
        foreach (var p in pts.OrderBy(q => (q - near).sqrMagnitude).Where((q, i) => i % 2 == 0).Take(120))
            for (int k = 0; k < 16; k++)
            {
                var ray = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward;
                if (!Physics.Raycast(p + Vector3.up * 1.2f, ray, out var hit, 30f, ~0, IG) || hit.distance < 1.5f) continue;
                var n = hit.normal; n.y = 0;
                if (n.sqrMagnitude < 0.5f || Vector3.Angle(-ray, n) > 35f) continue;
                var dir = -n.normalized;
                for (float d = 0.3f; d < 4f; d += 0.3f)
                {
                    var probe = hit.point + dir * d;
                    if (!OnPlane(probe, out var g) || !Headroom(g, 2.6f)) continue;
                    var o = g + dir * 1.2f;
                    if (!YardClear(o, dir)) break;
                    float score = hit.distance + (p - near).magnitude * 0.6f + d * 2f;
                    if (score < best)
                    {
                        best = score; found = true; bDir = dir; bOut = o;
                        bDoor = new Vector3(hit.point.x, p.y, hit.point.z) - dir * 0.12f;
                        bFace = Physics.Raycast(g + Vector3.up * 1.2f, -dir, out var back, d + 0.5f, ~0, IG) ? new Vector3(back.point.x, g.y, back.point.z) + dir * 0.12f : g;
                    }
                    break;
                }
            }
        if (!found) { Debug.LogWarning("Airlock: no outer wall with room for a yard; using the spawn direction."); bDoor = Near(r, near + r.Fwd * 6f); bOut = bDoor + r.Fwd * 3f; bFace = bOut; }
        outDir = bDir;

        var dark = Mat("Airlock_Frame", new Color(0.16f, 0.17f, 0.2f), 0.6f, 0.8f);
        var panel = Mat("Airlock_Panel", new Color(0.62f, 0.66f, 0.72f), 0.6f, 0.6f);
        var stripe = Mat("Airlock_Stripe", new Color(1f, 0.75f, 0.2f), 0.5f, 0f, new Color(1f, 0.7f, 0.15f) * 1.2f);
        Transform Frame(string name, Vector3 at, Vector3 facing)
        {
            var root = Group(name, r.root);
            root.position = at; root.rotation = Quaternion.LookRotation(facing);
            var e = root.eulerAngles;
            Vector3 L(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z));
            foreach (var x in new[] { -1.4f, 1.4f }) Prim(PrimitiveType.Cube, "Post", root, L(x, 1.5f, 0), new Vector3(0.3f, 3f, 0.4f), dark, true, e);
            Prim(PrimitiveType.Cube, "Lintel", root, L(0, 3.05f, 0), new Vector3(3.1f, 0.3f, 0.4f), dark, true, e);
            Prim(PrimitiveType.Cube, "Stripe", root, L(0, 2.85f, -0.21f), new Vector3(2.5f, 0.08f, 0.02f), stripe, false, e);
            return root;
        }
        var inside = Frame("Airlock", bDoor, bDir);
        var ie = inside.eulerAngles;
        Transform Half(string n, float x)
        {
            var h = Group(n, inside); h.localPosition = new Vector3(x, 0, 0); h.localRotation = Quaternion.identity;
            Prim(PrimitiveType.Cube, "Panel", h, inside.TransformPoint(new Vector3(x, 1.35f, 0)), new Vector3(1.25f, 2.7f, 0.14f), panel, true, ie);
            Prim(PrimitiveType.Cube, "Band", h, inside.TransformPoint(new Vector3(x, 1.35f, -0.08f)), new Vector3(1.25f, 0.12f, 0.02f), stripe, false, ie);
            return h;
        }
        var door = inside.gameObject.AddComponent<AirlockDoor>();
        door.leftHalf = Half("Left", -0.63f); door.rightHalf = Half("Right", 0.63f);
        door.lamp = Prim(PrimitiveType.Sphere, "Lamp", inside, inside.TransformPoint(new Vector3(0, 3.4f, -0.1f)), Vector3.one * 0.3f, Mat("Airlock_Lamp", Color.red, 0.9f, 0f, Color.red * 3f), false).GetComponent<Renderer>();
        door.openSound = Clip("Portal_Whoosh") ?? Clip("Energy_Pickup");
        PointLight(inside, inside.TransformPoint(new Vector3(0, 2.6f, -1.2f)), new Color(1f, 0.85f, 0.6f), 3f, 6f);
        // The same door seen from outside, standing open.
        var outer = Frame("AirlockOuter", bFace, -bDir);
        Prim(PrimitiveType.Cube, "Dark", outer, outer.TransformPoint(new Vector3(0, 1.4f, 0.1f)), new Vector3(2.5f, 2.8f, 0.05f), Mat("Airlock_Dark", new Color(0.02f, 0.02f, 0.03f), 0f), false, outer.eulerAngles);
        PointLight(outer, outer.TransformPoint(new Vector3(0, 2.6f, 1.2f)), new Color(1f, 0.85f, 0.6f), 2f, 5f);
        outside = Group("AirlockOutside", r.root);
        outside.position = bOut + Vector3.up * 0.1f; outside.rotation = Quaternion.LookRotation(bDir);
        door.outside = outside;
        return door;
    }

    /// <summary>The yard outside the lab: walls, a fast laser fence in the only gap (freeze it), a heavy
    /// plate (grow on it) and the portal locked in a cage the plate opens.</summary>
    static (SizeZone fence, SizeZone plate, Vector3 portalAt) AddYard(Room r, Transform outside, Vector3 f)
    {
        var O = outside.position; O.y -= 0.1f;
        var right = Vector3.Cross(Vector3.up, f);
        var rot = Quaternion.LookRotation(f); var e = rot.eulerAngles;
        Vector3 W(float x, float z, float y = 0f) => O + right * x + f * z + Vector3.up * y;
        var root = Group("Yard", r.root); root.position = O; root.rotation = rot;
        var wall = Mat("Yard_Wall", new Color(0.42f, 0.45f, 0.5f), 0.4f, 0.6f);
        var trim = Mat("Yard_Trim", Color.black, 0.8f, 0f, new Color(1f, 0.25f, 0.2f) * 1.5f);
        const float H = 7f, Z0 = 4.5f, Z1 = 17f, X = 6.2f;
        void Wall(string n, Vector3 c, Vector3 size)
        {
            Prim(PrimitiveType.Cube, n, root, c + Vector3.up * H * 0.5f, size + Vector3.up * H, wall, true, e);
            Prim(PrimitiveType.Cube, n + "Trim", root, c + Vector3.up * (H + 0.05f), size + new Vector3(0.05f, 0.1f, 0.05f), trim, false, e);
        }
        Wall("FrontL", W(-3.9f, Z0), new Vector3(4.6f, 0, 0.5f));
        Wall("FrontR", W(3.9f, Z0), new Vector3(4.6f, 0, 0.5f));
        Wall("SideL", W(-X, (Z0 + Z1) / 2), new Vector3(0.5f, 0, Z1 - Z0 + 0.5f));
        Wall("SideR", W(X, (Z0 + Z1) / 2), new Vector3(0.5f, 0, Z1 - Z0 + 0.5f));
        Wall("Back", W(0, Z1), new Vector3(2 * X + 0.5f, 0, 0.5f));

        // The laser fence: five rows sweeping fast, out of step. Too quick to time; freeze it.
        var gateRoot = Group("LaserFence", root);
        gateRoot.position = W(0, Z0); gateRoot.rotation = rot;
        var red = Mat("Laser_Red", new Color(1f, 0.1f, 0.1f), 0.5f, 0f, new Color(1f, 0.08f, 0.08f) * 6f);
        var post = Mat("Pylon_Dark", new Color(0.12f, 0.13f, 0.15f), 0.6f, 0.7f);
        var gate = gateRoot.gameObject.AddComponent<LaserGate>();
        gate.halfWidth = 1.6f; gate.zap = Clip("laserSmall_000") ?? Clip("laserLarge_000");
        var beams = new List<LaserGate.Beam>();
        float[] zs = { -0.9f, -0.45f, 0f, 0.45f, 0.9f }, sp = { 3.6f, 4.3f, 3.9f, 4.6f, 4.0f }, ph = { 0f, 1.3f, 2.6f, 3.9f, 5.2f };
        for (int i = 0; i < zs.Length; i++)
        {
            var row = Group("Beam", gateRoot); row.localPosition = new Vector3(0, 0, zs[i]); row.localRotation = Quaternion.identity;
            var lr = row.gameObject.AddComponent<LineRenderer>();
            lr.sharedMaterial = red; lr.startWidth = lr.endWidth = 0.06f; lr.positionCount = 2; lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var x in new[] { -1.75f, 1.75f })
                Prim(PrimitiveType.Cube, "Emitter", gateRoot, gateRoot.TransformPoint(new Vector3(x, 1.4f, zs[i])), new Vector3(0.18f, 2.8f, 0.18f), post, true, e);
            beams.Add(new LaserGate.Beam { line = lr, low = 0.08f, high = 2.6f, speed = sp[i], phase = ph[i], z = zs[i] });
        }
        gate.beams = beams.ToArray();
        gateRoot.gameObject.AddComponent<Freezable>();
        PointLight(gateRoot, W(0, Z0 - 1.5f, 2.2f), new Color(1f, 0.2f, 0.2f), 3f, 7f);

        var fence = AddZone(r, W(0, Z0 + 2.4f), "PastTheFence", SizeZone.Need.Any, new Vector3(2 * X - 0.6f, 5f, 2.6f));
        fence.transform.rotation = rot;

        // The heavy plate.
        var platePos = W(-3f, 11f);
        Prim(PrimitiveType.Cylinder, "YardPlate", root, platePos + Vector3.up * 0.06f, new Vector3(3f, 0.12f, 3f), Mat("Plate_Glow", new Color(0.4f, 0.38f, 0.33f), 0.2f, 0f, new Color(1f, 0.6f, 0.2f) * 0.6f), true);
        var plate = AddZone(r, platePos, "YardPlate_Big", SizeZone.Need.Big, new Vector3(3.2f, 6f, 3.2f), 1f);
        plate.transform.rotation = rot;

        // The cage the portal waits in; the plate drops its shutter.
        var cageMat = Mat("Cage_Metal", new Color(0.25f, 0.27f, 0.3f), 0.6f, 0.8f);
        float cx = 3.3f, cz0 = 12.4f, cw = 4.6f, ch = 4.4f;
        Prim(PrimitiveType.Cube, "CageL", root, W(cx - cw / 2, (cz0 + Z1) / 2, ch / 2), new Vector3(0.3f, ch, Z1 - cz0), cageMat, true, e);
        Prim(PrimitiveType.Cube, "CageRoof", root, W(cx, (cz0 + Z1) / 2, ch), new Vector3(cw + 0.3f, 0.3f, Z1 - cz0), cageMat, true, e);
        var shutter = Group("Shutter", root); shutter.position = W(cx, cz0); shutter.rotation = rot;
        Prim(PrimitiveType.Cube, "ShutterPanel", shutter, W(cx, cz0, ch / 2), new Vector3(cw, ch, 0.25f), cageMat, true, e);
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cube, "ShutterStripe", shutter, W(cx, cz0 - 0.14f, 0.6f + i * 1f), new Vector3(cw - 0.2f, 0.12f, 0.02f), Mat("Airlock_Stripe", new Color(1f, 0.75f, 0.2f), 0.5f, 0f, new Color(1f, 0.7f, 0.15f) * 1.2f), false, e);
        plate.door = shutter; plate.doorOffset = Vector3.down * (ch + 0.2f); plate.doorSeconds = 2f;
        PointLight(root, W(0, 10f, 6f), new Color(1f, 0.92f, 0.8f), 4f, 16f);
        return (fence, plate, W(cx, (cz0 + Z1) / 2 + 0.3f));
    }
    /// <summary>A high ledge only the Grapple Glove can reach: a pillar with a glowing hook above it.</summary>
    static GrappleAnchor AddLedge(Room r, Vector3 basePos, float top, Material mat, float width = 4f)
    {
        var root = Group("GrappleLedge", r.root);
        root.position = basePos;
        Prim(PrimitiveType.Cube, "Pillar", root, basePos + Vector3.up * top * 0.5f, new Vector3(width, top, width), mat, true, new Vector3(0, r.yaw, 0));
        Prim(PrimitiveType.Cube, "EdgeGlow", root, basePos + Vector3.up * (top - 0.06f), new Vector3(width + 0.06f, 0.1f, width + 0.06f), Mat("Ledge_Edge", Color.black, 0.8f, 0f, new Color(0.35f, 0.9f, 1f) * 2.5f), false, new Vector3(0, r.yaw, 0));
        var land = Group("LandAt", root); land.position = basePos + Vector3.up * (top + 0.15f);
        var hook = Group("Hook", root); hook.position = basePos + Vector3.up * (top + 2.2f);
        var glowG = Group("Glow", hook); glowG.position = hook.position;
        var hookMat = Mat("Grapple_Hook", new Color(0.1f, 0.3f, 0.35f), 0.9f, 0.6f, new Color(0.35f, 0.9f, 1f) * 4f);
        Prim(PrimitiveType.Sphere, "HookCore", glowG, hook.position, Vector3.one * 0.45f, hookMat, false);
        Prim(PrimitiveType.Cylinder, "HookRing", glowG, hook.position, new Vector3(0.9f, 0.04f, 0.9f), hookMat, false, new Vector3(90, r.yaw, 0));
        Prim(PrimitiveType.Cylinder, "HookPost", root, basePos + Vector3.up * (top + 1.1f), new Vector3(0.12f, 1.1f, 0.12f), Mat("Pylon_Dark", new Color(0.12f, 0.13f, 0.15f), 0.6f, 0.7f), false);
        PointLight(hook, hook.position, new Color(0.35f, 0.9f, 1f), 2.5f, 6f);
        var a = hook.gameObject.AddComponent<GrappleAnchor>();
        a.landAt = land; a.glow = glowG; a.sound = Clip("ropeThrow") ?? Clip("Portal_Whoosh");
        return a;
    }

    /// <summary>A gate of laser beams across the path, sized to the walls on either side.</summary>
    static LaserGate AddLaserGate(Room r, Vector3 center)
    {
        var root = Group("LaserGate", r.root);
        float L = 9f, R = 9f;
        Physics.SyncTransforms();
        if (Physics.Raycast(center + Vector3.up, -r.Right, out var hl, 12f, ~0, QueryTriggerInteraction.Ignore)) L = hl.distance;
        if (Physics.Raycast(center + Vector3.up, r.Right, out var hr, 12f, ~0, QueryTriggerInteraction.Ignore)) R = hr.distance;
        L = Mathf.Min(L, 9f); R = Mathf.Min(R, 9f);
        root.position = center + r.Right * (R - L) * 0.5f;
        root.rotation = Quaternion.Euler(0, r.yaw, 0);
        float half = (L + R) * 0.5f;
        var red = Mat("Laser_Red", new Color(1f, 0.1f, 0.1f), 0.5f, 0f, new Color(1f, 0.08f, 0.08f) * 6f);
        var post = Mat("Pylon_Dark", new Color(0.12f, 0.13f, 0.15f), 0.6f, 0.7f);
        var gate = root.gameObject.AddComponent<LaserGate>();
        gate.halfWidth = half;
        gate.zap = Clip("laserSmall_000") ?? Clip("laserLarge_000");
        // Four rows, each a different problem: jump the low one, time the sweeping ones, crawl/shrink under the fixed high one.
        var specs = new[] { (z: -1.5f, low: 0.28f, high: 0.28f, speed: 0f, phase: 0f),
                            (z: -0.5f, low: 0.3f, high: 1.8f, speed: 1.5f, phase: 0f),
                            (z: 0.5f, low: 0.95f, high: 0.95f, speed: 0f, phase: 0f),
                            (z: 1.5f, low: 0.3f, high: 1.9f, speed: 2.2f, phase: 2.2f) };
        var list = new List<LaserGate.Beam>();
        foreach (var s in specs)
        {
            var row = Group("Beam", root);
            row.localPosition = new Vector3(0, 0, s.z); row.localRotation = Quaternion.identity;
            var lr = row.gameObject.AddComponent<LineRenderer>();
            lr.sharedMaterial = red; lr.startWidth = lr.endWidth = 0.05f; lr.positionCount = 2; lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var x in new[] { -half, half })
                Prim(PrimitiveType.Cube, "Emitter", root, root.TransformPoint(new Vector3(x, 1.1f, s.z)), new Vector3(0.25f, 2.2f, 0.25f), post, true, new Vector3(0, r.yaw, 0));
            list.Add(new LaserGate.Beam { line = lr, low = s.low, high = s.high, speed = s.speed, phase = s.phase, z = s.z });
        }
        gate.beams = list.ToArray();
        PointLight(root, root.position + Vector3.up * 1.2f, new Color(1f, 0.15f, 0.15f), 2f, 6f);
        return gate;
    }

    static SmashNode AddNode(Room r, Vector3 pos, string name, Color color)
    {
        var root = Group(name, r.root);
        root.position = pos;
        var pad = Prim(PrimitiveType.Cylinder, "Pad", root, pos + Vector3.up * 0.05f, new Vector3(2.4f, 0.05f, 2.4f), Mat("Node_Pad", new Color(0.1f, 0.1f, 0.12f), 0.6f, 0.5f, color * 0.6f));
        var visual = Group("Visual", root);
        visual.position = pos + Vector3.up * 1.0f;
        var gemPath = Find("HeartGem", "Assets", "Prefab") ?? Find("Diamondo", "Assets", "Prefab");
        var crystal = gemPath != null ? Spawn(gemPath, visual, visual.position, 0, 1f) : null;
        var glow = Mat("Node_Glow_" + ColorUtility.ToHtmlStringRGB(color), color, 0.9f, 0f, color * 4f);
        if (crystal)
        {
            Normalize(crystal, 0.9f);
            foreach (var rend in crystal.GetComponentsInChildren<Renderer>()) rend.sharedMaterial = glow;
            foreach (var c in crystal.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (var an in crystal.GetComponentsInChildren<Animator>()) UnityEngine.Object.DestroyImmediate(an);
        }
        else Prim(PrimitiveType.Sphere, "Crystal", visual, visual.position, Vector3.one * 0.7f, glow, false);
        var auraPath = Find("Crystal effect red", "Assets", "Prefab");
        if (auraPath != null) Spawn(auraPath, visual, pos, 0, 1f);
        PointLight(visual, visual.position, color, 3f, 5f).transform.SetParent(visual, true);
        var node = root.gameObject.AddComponent<SmashNode>();
        node.visual = visual.gameObject;
        node.breakEffect = AssetDatabase.LoadAssetAtPath<GameObject>(Find("Red energy explosion", "Assets", "Prefab") ?? "");
        node.smashSound = Clip("impactPlate_heavy_000") ?? Clip("impactSoft_heavy_000");
        return node;
    }

    static SizeZone AddZone(Room r, Vector3 pos, string name, SizeZone.Need need, Vector3 size, float hold = 0f)
    {
        var z = Group(name, r.root);
        z.position = pos;
        z.rotation = Quaternion.Euler(0, r.yaw, 0);
        var zone = z.gameObject.AddComponent<SizeZone>();
        zone.requiredSize = need; zone.size = size; zone.holdSeconds = hold;
        zone.sound = Clip("Energy_Pickup");
        return zone;
    }

    /// <summary>A low hatch Clara can only enter when Small, with a glowing switch inside.</summary>
    /// <param name="crawlable">A crawl-height opening (Clara crawls in at normal size, or shrinks);
    /// otherwise a tiny hatch only Small Clara fits through.</param>
    static SizeZone AddVent(Room r, Vector3 pos, Material shell, bool crawlable = false)
    {
        var root = Group("Vent", r.root);
        root.position = pos;
        root.rotation = Quaternion.Euler(0, r.yaw + 180f, 0);
        Vector3 L(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z));
        var rot = root.eulerAngles;
        float h = crawlable ? 1.2f : 1.8f;          // outer height
        float gap = crawlable ? 0.95f : 0.7f;       // opening height (Small Clara stands ~0.52 m, Normal can't fit)
        Prim(PrimitiveType.Cube, "Roof", root, L(0, h - 0.05f, 0), new Vector3(2.4f, 0.1f, 2.4f), shell, true, rot);
        Prim(PrimitiveType.Cube, "Back", root, L(0, h * 0.5f, -1.15f), new Vector3(2.4f, h, 0.1f), shell, true, rot);
        Prim(PrimitiveType.Cube, "SideL", root, L(-1.15f, h * 0.5f, 0), new Vector3(0.1f, h, 2.4f), shell, true, rot);
        Prim(PrimitiveType.Cube, "SideR", root, L(1.15f, h * 0.5f, 0), new Vector3(0.1f, h, 2.4f), shell, true, rot);
        Prim(PrimitiveType.Cube, "FrontTop", root, L(0, (gap + h) * 0.5f, 1.15f), new Vector3(2.4f, h - gap, 0.1f), shell, true, rot);
        // Its own smooth floor, from a little outside the opening to the back wall, so no seam in the
        // room's floor can catch a small (or crawling) Clara at the entrance.
        var floorTop = root.position.y;
        foreach (var fh in Physics.RaycastAll(L(0, 0.5f, 0.4f), Vector3.down, 1.2f)) if (!fh.transform.IsChildOf(root)) floorTop = Mathf.Max(floorTop, fh.point.y);
        Prim(PrimitiveType.Cube, "VentFloor", root, new Vector3(L(0, 0, 0.3f).x, floorTop + 0.01f, L(0, 0, 0.3f).z), new Vector3(2.3f, 0.04f, 3.0f), shell, true, rot);
        var grille = Mat("Vent_Grille", new Color(0.2f, 0.22f, 0.25f), 0.7f, 0.8f, new Color(1f, 0.5f, 0.1f) * 0.6f);
        Prim(PrimitiveType.Cube, "Lip", root, L(0, gap + 0.02f, 1.2f), new Vector3(2.4f, 0.04f, 0.04f), grille, false, rot);
        var sw = Prim(PrimitiveType.Cube, "Switch", root, L(0, 0.15f, -0.9f), new Vector3(0.3f, 0.3f, 0.1f), Mat("Switch_Glow", Color.black, 0.5f, 0f, new Color(1f, 0.5f, 0.1f) * 3f), false, rot);
        PointLight(root, L(0, 0.3f, -0.6f), new Color(1f, 0.55f, 0.2f), 2f, 2.5f);
        // The whole inside of the vent, right up to the opening, counts: reaching the mouth is enough.
        var zone = AddZone(r, L(0, 0, 0.05f), "VentSwitch", SizeZone.Need.Small, new Vector3(2.2f, 1f, 2.5f));
        // Keep the little Tinies from loitering in (and blocking) the opening.
        foreach (var tn in r.root.GetComponentsInChildren<Tiny>(true))
            if ((tn.transform.position - pos).magnitude < 3.2f) UnityEngine.Object.DestroyImmediate(tn.gameObject);
        zone.transform.rotation = root.rotation;
        zone.indicator = sw.GetComponent<Renderer>();
        zone.crawlCounts = crawlable;
        return zone;
    }

    static StorySequence.Beat B(string who, string line, float s = 3.6f, Transform shot = null, Transform look = null, float push = 0.5f) => Beat(who, line, s, shot, look, push);

    /// <summary>A beat framed live on a character (and on Clara too when she's the speaker).</summary>
    static StorySequence.Beat On(Transform subject, string who, string line, float s = 3.6f, float bringWithin = 0f)
    {
        var b = Beat(who, line, s, null, null, 0.3f);
        b.subject = subject; b.bringWithin = bringWithin;
        return b;
    }

    static Transform ShotAt(Room r, string name, Vector3 target, float dist, float height, float angle)
    {
        var dir = Quaternion.Euler(0, r.yaw + angle, 0) * Vector3.back;
        return Shot(name, r.root, target + dir * dist + Vector3.up * height, target + Vector3.up * 1.2f);
    }

    static GameObject AddCharacter(Room r, string prefab, Vector3 pos, float yaw, float scale = 1f)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharDir}/{prefab}.prefab");
        if (!p) return null;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
        g.transform.SetParent(r.root, true);
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        g.transform.localScale = p.transform.localScale * scale;
        return g;
    }

    static string Done(Room r, string name)
    {
        Save();
        return $"{name} built: {r.open.Count} open points, spawn {r.spawn}";
    }

    // ============================================================ HOME (opening)
    public static string BuildHome()
    {
        // Home is the furnished flat upstairs: Clara starts in the living room, her workbench
        // (the computer desk) is behind her, and Adam is playing on the rug by the TV.
        var r = Begin(HomeSrc, "Home", 9f, FlatLiving, 180f, false);
        EnsureLighting(new Color(0.45f, 0.5f, 0.65f), new Color(0.35f, 0.33f, 0.38f), new Color(0.18f, 0.16f, 0.16f), 0.6f, new Color(0.6f, 0.7f, 1f));
        AddLookVolume("Home", 0.5f, -0.4f, new Color(0.85f, 0.88f, 1f), 0.3f);
        r.director.roomTitle = "Echo of a Mother";
        r.director.roomSubtitle = "Home. The night it began.";
        // Warm lamp light in the living room and over the workbench.
        PointLight(r.root, FlatLiving + new Vector3(0.5f, 1.9f, -1.0f), new Color(1f, 0.82f, 0.6f), 2.2f, 7f);
        PointLight(r.root, FlatDesk + new Vector3(0f, 2.2f, 1.2f), new Color(1f, 0.88f, 0.7f), 1.6f, 5f);
        r.director.music = Clip("Music_Room4_Fort_Lullaby");
        r.director.musicVolume = 0.35f;

        var adamPos = Near(r, new Vector3(0.6f, 4.1f, -2.4f));
        var adam = AddCharacter(r, "AdamKid", adamPos, 90f);
        if (adam) adam.AddComponent<AdamCompanion>(); // looks at Mom and follows her around the flat
        // The device sits on the workbench, next to the computer.
        var benchTop = FlatDesk + new Vector3(0.6f, 0.8f, 0f);
        Physics.SyncTransforms();
        // Start the ray below the wall shelves (they hang ~2 m up) so it lands on the desk itself.
        if (Physics.Raycast(FlatDesk + new Vector3(0.6f, 1.25f, 0f), Vector3.down, out var deskHit, 1.2f, ~0, QueryTriggerInteraction.Ignore) && deskHit.point.y > FlatDesk.y + 0.4f && deskHit.point.y < FlatDesk.y + 1.2f)
            benchTop = deskHit.point;
        var devicePos = Near(r, FlatDesk + new Vector3(0.2f, 0f, 1.1f)); // where Clara stands to grab it
        var device = Group("SizeDevice", r.root);
        device.position = benchTop + Vector3.up * 0.2f;
        // The size device: a wrist cuff with a glowing core, hovering and turning over the bench.
        var caseMat = Mat("Device_Case", new Color(0.75f, 0.78f, 0.85f), 0.8f, 0.8f);
        var coreMat = Mat("Device_Core", Color.black, 0.9f, 0f, new Color(0.3f, 0.9f, 1f) * 5f);
        Prim(PrimitiveType.Cylinder, "Cuff", device, device.position, new Vector3(0.32f, 0.07f, 0.32f), caseMat, false);
        Prim(PrimitiveType.Cylinder, "Inner", device, device.position, new Vector3(0.24f, 0.08f, 0.24f), Mat("Device_Inner", new Color(0.1f, 0.1f, 0.12f), 0.5f), false);
        Prim(PrimitiveType.Sphere, "Core", device, device.position + new Vector3(0f, 0.02f, 0.17f), Vector3.one * 0.12f, coreMat, false);
        foreach (var x in new[] { -0.12f, 0.12f }) Prim(PrimitiveType.Cube, "Fin", device, device.position + new Vector3(x, 0.03f, 0.12f), new Vector3(0.03f, 0.05f, 0.1f), coreMat, false);
        PointLight(device, device.position + Vector3.up * 0.4f, new Color(0.3f, 0.9f, 1f), 3.5f, 3.5f);
        var shadowPos = Near(r, new Vector3(2.8f, 4.1f, 1.2f));
        var shadow = AddCharacter(r, "ShadowHuman", shadowPos, 200f, 1.6f);
        if (shadow) shadow.SetActive(false);
        // The tear in the air the Shadow comes out of (and leaves through, carrying Adam).
        var tear = Group("Tear", r.root);
        tear.position = shadowPos;
        if (!Spawn(Find("Portal blue", "Assets", "Prefab") ?? "", tear, shadowPos + Vector3.up * 1.3f, 0, 1.8f))
            Prim(PrimitiveType.Sphere, "Rift", tear, shadowPos + Vector3.up * 1.3f, new Vector3(1.6f, 2.4f, 0.1f), Mat("Tear_Glow", Color.black, 0.5f, 0, new Color(0.5f, 0.3f, 1f) * 4f), false, new Vector3(0, 200f, 0));
        PointLight(tear, shadowPos + Vector3.up * 1.4f, new Color(0.55f, 0.35f, 1f), 3f, 7f);
        tear.gameObject.SetActive(false);
        var abduction = r.root.gameObject.AddComponent<AbductionScene>();
        abduction.shadow = shadow ? shadow.transform : null; abduction.adam = adam ? adam.transform : null; abduction.tear = tear;
        abduction.tearSound = Clip("Portal_Whoosh");

        var wide = ShotAt(r, "Shot_Wide", r.spawn + r.Fwd * 2f, 6f, 2.6f, 25f);
        var onAdam = ShotAt(r, "Shot_Adam", adamPos, 1.8f, 1.55f, 180f + 20f);
        var onClara = ShotAt(r, "Shot_Clara", r.spawn, 1.8f, 1.55f, -160f);
        var onShadow = ShotAt(r, "Shot_Shadow", shadowPos, 6f, 0.5f, 200f);

        var intro = Story("Intro", r.root,
            B("", "Dr. Clara Wren. Inventor. Mother. Always five minutes from finishing something.", 4.5f, wide),
            B("Adam", "Mom! Mom, look, I finished my robot! Will you watch it walk?", 3.8f, onAdam),
            B("Clara", "In five minutes, sweetheart. I'm so close to getting the device to work.", 3.8f, onClara),
            B("Adam", "...You always say five minutes.", 3f, onAdam));
        var shadowT = shadow ? shadow.transform : null;
        var after = Story("TheShadow", r.root,
            On(shadowT, "", "The lights flicker. The air behind them tears open, and something tall steps out.", 3.2f),
            On(shadowT, "Adam", "Mom...? MOM!", 2.6f),
            On(shadowT, "", "The Shadow lifts Adam off the floor and carries him back into the tear.", 4.6f),
            B("Clara", "ADAM! No, no, no... The device. If I can follow it...", 3.8f, onClara));
        after.beats[0].onBeat = new UnityEngine.Events.UnityEvent();
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(after.beats[0].onBeat, abduction.Play);
        r.director.intro = intro;

        var grab = AddZone(r, devicePos, "GrabDevice", SizeZone.Need.Any, new Vector3(1.6f, 2f, 1.6f));
        // His robot stays on the rug where he was playing; he trails after her, and when she goes to see it he's there.
        var watch = AddZone(r, adamPos, "WatchRobot", SizeZone.Need.Any, new Vector3(2.4f, 2f, 2.4f));
        r.director.objectives = new Objective[] { watch, grab };
        r.director.objectiveHints = new[] { "Adam wants you to see his robot. Go to him.", "Grab the size device from your workbench." };
        r.director.objectiveIntros = new StorySequence[] { null, after };
        var outro = Story("Outro", r.root,
            B("Clara", "Shrink. Grow. Whatever it takes. I'm coming, Adam.", 3.5f, onClara));
        r.director.outro = outro;
        var pick = device.gameObject.AddComponent<DevicePickup>();
        pick.grab = grab; pick.pickupSound = Clip("Energy_Pickup");
        AddPortal(r, shadowPos);
        r.director.exitHint = "The tear in the air is still open. Follow the Shadow!";
        r.director.resetTools = true;
        r.director.autoCrawl = false; // every table in the flat would drop her into a crawl
        return Done(r, "Home");
    }

    // ============================================================ TITLE
    public static string BuildTitle()
    {
        FromEnvironment(HomeSrc, "Title");
        StripDemo(out float yaw);
        EnsureLighting(new Color(0.5f, 0.5f, 0.65f), new Color(0.35f, 0.33f, 0.4f), new Color(0.18f, 0.16f, 0.18f), 0.7f, new Color(0.7f, 0.75f, 1f));
        AddLookVolume("Title", 0.8f, 0.3f, new Color(0.9f, 0.85f, 1f), 0.35f);
        var b = WorldBounds();
        Ground(FlatLiving, out var center, 0.6f, 3f);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 50f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
        var pivot = Group("CameraPivot");
        pivot.position = center + Vector3.up * 1.2f;
        var arm = Group("Arm", pivot);
        arm.position = pivot.position + new Vector3(0, 0.5f, -2.6f); // small orbit: the flat's living room is cosy
        arm.LookAt(pivot.position);
        camGo.transform.SetPositionAndRotation(arm.position, arm.rotation);
        var clara = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharDir}/ClaraHuman.prefab");
        var preview = (GameObject)PrefabUtility.InstantiatePrefab(clara);
        preview.transform.position = center;
        var shot = Shot("CustomizeShot", null, center + new Vector3(-0.9f, 1.3f, 2.4f), center + new Vector3(-0.6f, 1.0f, 0));
        PointLight(preview.transform, center + new Vector3(0.6f, 2f, 1.5f), new Color(1f, 0.9f, 0.8f), 3f, 6f);
        var ts = new GameObject("TitleScreen").AddComponent<TitleScreen>();
        ts.music = Clip("Music_Title_Piano");
        ts.cameraPivot = pivot;
        ts.customizeShot = shot;
        ts.claraPreview = preview.transform;
        ts.moveSound = Clip("click_001") ?? Clip("Interface_Click");
        ts.submitSound = Clip("confirmation_001") ?? Clip("select_001");
        Save();
        return "Title built";
    }

    // ============================================================ ROOM 1: the future lab (Warden-7)
    public static string BuildRoom1()
    {
        var r = Begin(Room1Src, "Room01", 24f);
        EnsureLighting(new Color(0.55f, 0.62f, 0.75f), new Color(0.38f, 0.42f, 0.5f), new Color(0.18f, 0.18f, 0.2f), 1.0f, new Color(0.85f, 0.9f, 1f));
        AddLookVolume("Room01", 0.9f, 0.35f, new Color(0.9f, 0.95f, 1f), 0.25f);
        r.director.roomTitle = "Room 1: The Future Lab";
        r.director.roomSubtitle = "Year 2149. Something here remembers you.";
        r.director.music = Load<AudioClip>("Exploration", "Assets") ?? Clip("Music_Room1_Lab_Synth");
        r.director.musicVolume = 0.45f;

        var shell = Mat("Lab_Shell", new Color(0.55f, 0.6f, 0.68f), 0.7f, 0.6f);
        var ventPos = Ahead(r, 6f, 3f);
        var vent = AddVent(r, ventPos, shell, true);
        // The fight happens inside the lab: only points on the lab's own floor (not the backdrop ground
        // plane outside its walls), at the start level, with headroom. The arena is the middle of those.
        bool OnLabFloor(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var fh, 1.5f) && fh.collider.name != "Plane";
        var labPts = r.open.Where(p => Mathf.Abs(p.y - r.spawn.y) < 0.35f && OnLabFloor(p) && Headroom(p, 2.6f) && (p - ventPos).magnitude > 4f).ToList();
        var aim = Ahead(r, 10f);
        var arena = labPts.Count > 0 ? labPts.OrderBy(p => (p - aim).sqrMagnitude).First() : Ahead(r, 14f);
        var floorPts = labPts.Where(p => (p - arena).magnitude < 9f).ToList();
        if (floorPts.Count < 3) floorPts = labPts;
        // Its power runs through 4 pylons around the arena: only Big Clara is strong enough to topple one.
        var nodes = Spread(floorPts.Where(p => (p - arena).magnitude > 3f).DefaultIfEmpty(arena).ToList(), 4, ventPos, 3.5f)
            .Select((p, i) => AddProp(r, p, "PowerPylon" + (i + 1), "pylon", arena)).ToArray();
        // A laser security gate between the landing spot and the rest of the lab.
        AddLaserGate(r, Ahead(r, 3.2f));

        // Warden-7: the High-Poly Drone if it downloaded, else a built drone.
        var boss = Group("Warden-7", r.root);
        boss.position = arena + Vector3.up * 3.4f; // low enough to stay in view
        var dronePath = Find("Drone", "Assets/R3DWorks", "Prefab") ?? Find("Drone", "Assets/AK Studio Art", "Prefab");
        var drone = dronePath != null ? Spawn(dronePath, boss, boss.position, 0, 1f) : null;
        if (drone) Normalize(drone, 2.4f);
        else
        {
            var metal = Mat("Drone_Metal", new Color(0.25f, 0.27f, 0.3f), 0.8f, 0.9f);
            var eye = Mat("Drone_Eye", Color.black, 0.9f, 0f, new Color(1f, 0.2f, 0.3f) * 5f);
            Prim(PrimitiveType.Sphere, "Body", boss, boss.position, new Vector3(1.4f, 0.9f, 1.4f), metal, false);
            Prim(PrimitiveType.Sphere, "Eye", boss, boss.position + Vector3.forward * 0.62f, Vector3.one * 0.35f, eye, false);
            foreach (var x in new[] { -1, 1 })
                Prim(PrimitiveType.Cylinder, "Rotor", boss, boss.position + new Vector3(x * 1.1f, 0.3f, 0), new Vector3(1.1f, 0.03f, 1.1f), metal, false);
        }
        PointLight(boss, boss.position + Vector3.down * 0.8f, new Color(1f, 0.3f, 0.35f), 5f, 10f).transform.SetParent(boss, true);
        PointLight(boss, boss.position + Vector3.up * 1.2f, new Color(0.8f, 0.9f, 1f), 4f, 6f).transform.SetParent(boss, true); // rim light so it reads against the ceiling
        // Its searchlight, and the lit circle it throws on the floor.
        var sl = new GameObject("Searchlight").AddComponent<Light>();
        sl.transform.SetParent(boss, false); sl.transform.position = boss.position + Vector3.down * 0.5f;
        sl.type = LightType.Spot; sl.spotAngle = 42f; sl.range = 14f; sl.intensity = 60f; sl.color = new Color(1f, 0.95f, 0.8f); sl.shadows = LightShadows.None;
        const string ringPath = "Assets/_Game/Generated/Searchlight_Ring.mat";
        var ringMat = AssetDatabase.LoadAssetAtPath<Material>(ringPath);
        if (!ringMat) { ringMat = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(ringMat, ringPath); }
        ringMat.color = new Color(1f, 0.95f, 0.8f, 0.28f);
        var ring = Prim(PrimitiveType.Cylinder, "SearchlightSpot", r.root, arena + Vector3.up * 0.04f, new Vector3(4.4f, 0.005f, 4.4f), ringMat, false);
        var bc = boss.gameObject.AddComponent<Boss>();
        bc.kind = Boss.Kind.Drone; bc.displayName = "WARDEN-7"; bc.body = boss; bc.arenaCenter = arena; bc.arenaRadius = 9f; bc.hoverHeight = 5f;
        bc.weakPoints = nodes; bc.attackInterval = 2.4f; bc.moveSpeed = 4.5f; bc.hoverHeight = 3.4f;
        bc.searchlight = sl; bc.spotRing = ring.transform; bc.spotRadius = 2.2f; bc.spotSpeed = 3.4f;
        bc.attackSound = Clip("laserLarge_000") ?? Clip("laserSmall_000");
        bc.hurtSound = Clip("explosionCrunch_000"); bc.defeatSound = Clip("lowFrequency_explosion_000");
        bc.defeatEffect = AssetDatabase.LoadAssetAtPath<GameObject>(Find("Explosion", "Assets/Hovl Studio", "Prefab") ?? "");

        AddEnergyCores(r, 4);
        AddTinies(r, 5, Ahead(r, 8f));
        var onClara = ShotAt(r, "Shot_Clara", r.spawn, 2.2f, 1.55f, 180f + 20f);
        var wide = ShotAt(r, "Shot_Wide", r.spawn + r.Fwd * 6f, 12f, 5f, 15f);
        var onBoss = Shot("Shot_Boss", r.root, arena - r.Fwd * 9f + Vector3.up * 2.5f, boss.position);
        var onVent = ShotAt(r, "Shot_Vent", ventPos, 3.5f, 0.8f, 160f);
        r.director.intro = Story("Intro", r.root,
            B("", "The shadow's trail ends in a city that hasn't happened yet.", 4f, wide),
            B("Clara", "Where... when am I? Adam? ADAM!", 3.2f, onClara),
            B("Clara", "The device is still warm. Small, normal, big. Let's see what it can really do.", 4f, onClara));
        var bossIntro = Story("BossIntro", r.root,
            B("WARDEN-7", "UNREGISTERED LIFEFORM. SIZE: IRREGULAR. INITIATING CORRECTION.", 3.6f, onBoss),
            B("Clara", "The switch woke it up! It's fed by those power pylons... if I overload them, it falls. But that searchlight...", 4.4f, onClara));
        r.director.objectives = new Objective[] { vent, bc };
        r.director.objectiveHints = new[] { "The lab's main power switch is inside that low vent. Crawl in with {Crawl} (or shrink with {Shrink}) and flip it.", "Warden-7's searchlight hunts you: in the light it fires fast. Shrink ({Shrink}) to hide from it. Overload its 4 power pylons: at normal size, hold {Interact} next to one for 2 seconds, out of the light." };
        r.director.objectiveIntros = new[] { Story("VentIntro", r.root, B("Clara", "A maintenance vent. Too low to walk into... I'll have to crawl.", 3.2f, onVent)), bossIntro };
        r.director.objectiveMusic = new[] { null, Clip("Music_Room3_Boss_Chase") };
        r.director.outro = Story("Outro", r.root,
            On(boss, "", "Warden-7 crashes to the floor. Its stasis emitter is still humming: Clara pulls it free.", 4.2f),
            B("", "For a second, something tiny in little overalls darts past... and is gone.", 3.8f, wide),
            B("Clara", "...Adam has overalls just like those.", 3.2f, onClara));
        r.director.reward = AddReward(r, "Stasis", boss);
        r.director.rewardAfterObjective = 1; // the beam is earned here and needed outside straight away

        // With Warden-7 down, the airlock opens: outside is a fenced yard with the portal locked in a cage.
        var door = AddAirlock(r, labPts.Count > 0 ? labPts : r.open, arena, out var outside, out var outDir);
        var yard = AddYard(r, outside, outDir);
        bc.weakPoints = nodes;
        r.director.objectives = new Objective[] { vent, bc, door, yard.fence, yard.plate };
        r.director.objectiveHints = new[] {
            r.director.objectiveHints[0], r.director.objectiveHints[1],
            "With Warden-7 down, the lab's airlock unlocked. Head outside through the green door.",
            "A laser fence guards the yard, far too fast to run through. Face it and press {UseTool}: the Stasis Beam freezes it for 5 seconds. Then walk through.",
            "The portal is locked in that cage. Out here there's room to grow: press {Grow} and stand on the heavy plate." };
        r.director.objectiveIntros = new[] { r.director.objectiveIntros[0], r.director.objectiveIntros[1], null,
            Story("FenceIntro", r.root, B("Clara", "Fresh air... and another fence of lasers. Too fast to dodge. But they're moving parts, and this beam stops moving parts.", 4.6f, ShotAt(r, "Shot_Fence", yard.fence.transform.position, 6f, 2.2f, 200f))),
            null };
        r.director.objectiveMusic = new[] { null, Clip("Music_Room3_Boss_Chase"), null, null, null };
        AddPortal(r, yard.portalAt);
        Connect(r, "The cage is open: the Shadow went through that portal. Follow it!", false);
        return Done(r, "Room01");
    }

    // ============================================================ ROOM 2: the jungle (Ripjaw)
    public static string BuildRoom2()
    {
        var r = Begin(Room2Src, "Room02", 22f);
        EnsureLighting(new Color(0.7f, 0.78f, 0.85f), new Color(0.5f, 0.55f, 0.45f), new Color(0.25f, 0.22f, 0.18f));
        AddLookVolume("Room02", 0.6f, 0.1f, new Color(1f, 0.97f, 0.9f), 0.25f);
        r.director.roomTitle = "Room 2: The Jungle";
        r.director.roomSubtitle = "Sixty-six million years ago. Something is hunting.";
        r.director.music = Clip("Music_Room2_Jungle_Drums");
        r.director.musicVolume = 0.5f;

        // Stone plate that only Big Clara is heavy enough to press: it drops a log barrier.
        var platePos = Ahead(r, 7f, -2f);
        var stone = Mat("Jungle_Stone", new Color(0.45f, 0.43f, 0.4f), 0.2f);
        var plateTop = platePos;
        Prim(PrimitiveType.Cylinder, "PressurePlate", r.root, plateTop + Vector3.up * 0.06f, new Vector3(3f, 0.12f, 3f), Mat("Plate_Glow", new Color(0.4f, 0.38f, 0.33f), 0.2f, 0f, new Color(1f, 0.6f, 0.2f) * 0.6f));
        var plate = AddZone(r, plateTop, "BigPlate", SizeZone.Need.Big, new Vector3(3.2f, 4f, 3.2f), 2f);
        var barrierPos = Ahead(r, 11f);
        var barrier = Group("LogBarrier", r.root);
        barrier.position = barrierPos;
        var wood = Mat("Jungle_Log", new Color(0.36f, 0.24f, 0.15f), 0.2f);
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cylinder, "Log", barrier, barrierPos + Vector3.up * (0.35f + i * 0.62f), new Vector3(0.6f, 3.5f, 0.6f), wood, true, new Vector3(0, r.yaw, 90));
        plate.door = barrier; plate.doorOffset = Vector3.down * 3.2f;

        // The jungle boss: a real animated dinosaur from the PBR Animated Dinosaurs pack if it's
        // imported, else Ripjaw built from primitives (a stylized raptor).
        var arena = Ahead(r, 17f);
        var rip = Group("Ripjaw", r.root);
        rip.position = arena;
        var dino = DinoKit.MakeDinosaur(rip, arena, r.yaw + 180f, out var dinoAnim, out var dinoName);
        if (!dino) {
        var hide = Mat("Raptor_Hide", new Color(0.28f, 0.36f, 0.22f), 0.35f);
        var belly = Mat("Raptor_Belly", new Color(0.75f, 0.68f, 0.5f), 0.3f);
        var eyeM = Mat("Raptor_Eye", Color.black, 0.9f, 0, new Color(1f, 0.7f, 0.1f) * 3f);
        Prim(PrimitiveType.Capsule, "Body", rip, arena + new Vector3(0, 1.4f, 0), new Vector3(1f, 1.3f, 1f), hide, false, new Vector3(80, 0, 0));
        Prim(PrimitiveType.Capsule, "Neck", rip, arena + new Vector3(0, 2.1f, 1.1f), new Vector3(0.45f, 0.7f, 0.45f), hide, false, new Vector3(35, 0, 0));
        Prim(PrimitiveType.Capsule, "Head", rip, arena + new Vector3(0, 2.6f, 1.7f), new Vector3(0.5f, 0.55f, 0.5f), hide, false, new Vector3(80, 0, 0));
        Prim(PrimitiveType.Cube, "Jaw", rip, arena + new Vector3(0, 2.4f, 1.95f), new Vector3(0.35f, 0.12f, 0.6f), belly, false);
        foreach (var x in new[] { -0.18f, 0.18f }) Prim(PrimitiveType.Sphere, "Eye", rip, arena + new Vector3(x, 2.75f, 1.85f), Vector3.one * 0.12f, eyeM, false);
        Prim(PrimitiveType.Capsule, "Tail", rip, arena + new Vector3(0, 1.5f, -1.8f), new Vector3(0.45f, 1.4f, 0.45f), hide, false, new Vector3(-75, 0, 0));
        foreach (var x in new[] { -0.35f, 0.35f }) Prim(PrimitiveType.Capsule, "Leg", rip, arena + new Vector3(x, 0.6f, -0.1f), new Vector3(0.35f, 0.65f, 0.35f), hide, false);
        rip.rotation = Quaternion.Euler(0, r.yaw + 180f, 0);
        }
        var trees = Spread(r.open.Where(p => (p - arena).magnitude < 11f && (p - arena).magnitude > 3f).ToList(), 4, arena, 3.5f)
            .Select((p, i) => AddProp(r, p, "DeadTree" + (i + 1), "tree", arena)).ToArray();
        var bc = rip.gameObject.AddComponent<Boss>();
        bc.kind = Boss.Kind.Stalker; bc.displayName = "RIPJAW"; bc.body = rip; bc.arenaCenter = arena; bc.arenaRadius = 9f; bc.moveSpeed = 3.6f; bc.attackInterval = 3.3f;
        bc.weakPoints = trees;
        bc.attackSound = Clip("Size_Blocked_Bonk"); bc.hurtSound = Clip("impactPlank_medium_000"); bc.defeatSound = Clip("impactSoft_heavy_004");
        if (dino)
        {
            bc.displayName = dinoName; bc.animator = dinoAnim; bc.chargeAttack = true; bc.contactRange = 2.6f;
            bc.attackSound = Clip("lowFrequency_explosion_000") ?? bc.attackSound;
        }
        var bossT = rip;

        AddEnergyCores(r, 4);
        AddTinies(r, 6, Ahead(r, 6f));
        var wide = ShotAt(r, "Shot_Wide", r.spawn + r.Fwd * 5f, 10f, 4f, 30f);
        var onClara = ShotAt(r, "Shot_Clara", r.spawn, 2.2f, 1.55f, 200f);
        var onRip = Shot("Shot_Ripjaw", r.root, arena - r.Fwd * 7f + Vector3.up * 1.6f, arena + Vector3.up * 1.8f);
        var onPlate = ShotAt(r, "Shot_Plate", platePos, 9f, 3.5f, 150f);
        r.director.intro = Story("Intro", r.root,
            B("", "The portal spits her out into heat, green and noise.", 3.6f, wide),
            B("Clara", "A jungle. And those little people again... they keep running from me.", 4f, onClara));
        r.director.objectives = new Objective[] { plate, bc };
        r.director.objectiveHints = new[] { "Logs block the path. Grow with {Grow} and stand on the stone pressure plate to drop them.", "It can't be hurt directly. When it roars, sidestep the charge! Grow and slam the 4 dead trees around it. It gets angrier with every one." };
        r.director.objectiveIntros = new[] {
            Story("PlateIntro", r.root, B("Clara", "Logs block the way... and that stone plate looks heavy. Heavier than me. For now.", 3.8f, onPlate)),
            Story("RipIntro", r.root, On(bossT, "", "The ground shakes. Something huge steps out of the trees.", 3f), On(bossT, "Clara", "Stay calm, Clara. When it roars, it charges. Dodge it... and those dead trees could bring it down.", 4.2f)) };
        r.director.objectiveMusic = new[] { null, Clip("Music_Room3_Boss_Chase") };
        r.director.outro = Story("Outro", r.root,
            On(bossT, "", "The beast collapses under the falling trees. Something small and blue lies in the trampled grass.", 4.8f),
            B("Clara", "Another core is missing from my belt. Who keeps taking them?", 3.4f, onClara),
            B("", "Every time she grows, the screen's edges stay a little darker.", 3.4f, wide));
        AddPortal(r, Near(r, arena + r.Fwd * 7f));
        Connect(r, "The Shadow slipped through another portal. Don't lose it!");
        r.director.toolsAtStart = Tool.Freeze;
        r.director.reward = AddReward(r, "Shoe", rip);
        return Done(r, "Room02");
    }

    // ============================================================ ROOM 3: the historic courtyard (the Thief)
    public static string BuildRoom3()
    {
        var r = Begin(Room3Src, "Room03", 22f, new Vector3(-480f, 3f, -15f), -63f);
        foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (!mb) continue;
            var script = MonoScript.FromMonoBehaviour(mb);
            var path = script ? AssetDatabase.GetAssetPath(script) : "";
            if (path.StartsWith("Assets/Unity Technologies") && !path.Contains("Reflection") && !path.Contains("Water")) UnityEngine.Object.DestroyImmediate(mb);
        }
        EnsureLighting(new Color(0.75f, 0.72f, 0.7f), new Color(0.55f, 0.5f, 0.45f), new Color(0.25f, 0.22f, 0.2f));
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>()) if (l.type == LightType.Directional) { l.intensity = 1.7f; l.color = new Color(1f, 0.9f, 0.78f); l.transform.rotation = Quaternion.Euler(42f, -60f, 0f); l.shadows = LightShadows.Soft; }
        AddLookVolume("Room03", 0.7f, 0.6f, new Color(1f, 0.93f, 0.85f), 0.3f);
        r.director.roomTitle = "Room 3: The Clocktower";
        r.director.roomSubtitle = "1889. The hour the clocks stopped.";
        r.director.music = Clip("Music_Room3_Clocktower_MusicBox");
        r.director.musicVolume = 0.5f;

        // A mouse-hole in a wooden panel: only Small Clara fits.
        var holePos = Ahead(r, 6f, 2.5f);
        var wood = Mat("Clock_Wood", new Color(0.42f, 0.27f, 0.16f), 0.45f);
        var vent = AddVent(r, holePos, wood);
        var thiefStart = Ahead(r, 9f, -2f);
        // Hiding spots on the same ground as the thief, so he never runs somewhere Clara can't follow.
        var groundPts = r.open.Where(p => Mathf.Abs(p.y - thiefStart.y) < 0.3f && (p - thiefStart).magnitude < 16f && (p - holePos).magnitude > 3f && Headroom(p, 1.2f)).ToList();
        var spots = Spread(groundPts.Count >= 5 ? groundPts : r.open, 5, r.spawn, 5f);
        var adam = AddCharacter(r, "AdamKid", thiefStart, r.yaw + 180f, 0.22f);
        var chase = Group("ThiefChase", r.root).gameObject.AddComponent<ThiefChase>();
        chase.thief = adam ? adam.transform : null;
        chase.hidingSpots = spots.Select((p, i) => { var t = Group("Hide" + i, r.root); t.position = p; return t; }).ToArray();
        chase.tagSound = Clip("Tiny_Pop"); chase.laughSound = Clip("Tiny_Chatter");
        chase.runSpeed = 3.5f; chase.tagsNeeded = 4;
        if (adam) adam.AddComponent<Freezable>();

        AddEnergyCores(r, 3);
        AddTinies(r, 4, Ahead(r, 5f));
        var wide = ShotAt(r, "Shot_Wide", r.spawn + r.Fwd * 4f, 10f, 4.5f, -25f);
        var onClara = ShotAt(r, "Shot_Clara", r.spawn, 2.2f, 1.55f, 160f);
        var onThief = ShotAt(r, "Shot_Thief", thiefStart, 1.4f, -0.4f, 180f);
        var onHole = ShotAt(r, "Shot_Hole", holePos, 3.5f, 0.8f, 160f);
        var robotMarker = Group("Robot", r.root); robotMarker.position = thiefStart;
        r.director.intro = Story("Intro", r.root,
            B("", "Bells that never ring. Gears that never turn. A courtyard frozen at midnight.", 4.2f, wide),
            B("Clara", "Two sets of footprints. A child's... and a pair that match my boots exactly.", 4.2f, onClara));
        r.director.objectives = new Objective[] { vent, chase };
        r.director.objectiveHints = new[] { "The clock's release lever is behind that tiny hatch. Shrink with {Shrink}.", "Tag the little thief 4 times! He's too quick to catch, so freeze him with the Stasis Beam ({UseTool}) and grab him. He hides from Big you." };
        r.director.objectiveIntros = new[] {
            Story("HoleIntro", r.root, B("Clara", "The release lever is through that hatch.", 3f, onHole)),
            Story("ThiefIntro", r.root,
                On(adam ? adam.transform : null, "", "A tiny figure in little overalls darts out of the shadows, clutching a stolen energy core.", 3.6f, 3.2f),
                On(adam ? adam.transform : null, "Clara", "You! You've been stealing from me since the lab! Give it BACK!", 3.6f),
                On(adam ? adam.transform : null, "", "He stops to look back at her, as if waiting... then bolts.", 3f)) };
        r.director.objectiveMusic = new[] { null, Clip("Music_Room3_Boss_Chase") };
        r.director.outro = Story("Outro", r.root,
            On(adam ? adam.transform : null, "", "The thief goes still. Something small and familiar drops from his hands.", 3.8f, 2.2f),
            On(adam ? adam.transform : null, "Clara", "Adam's toy robot. ...Adam? Is that... you?", 3.6f),
            B("", "In the polished brass, her reflection moves a beat late, and a little too big.", 4f, onClara));
        AddPortal(r, Near(r, r.spawn + r.Fwd * 16f));
        r.director.reward = AddReward(r, "Robot", adam ? adam.transform : null);
        Connect(r, "The Shadow is heading home... through the last portal.");
        r.director.toolsAtStart = Tool.Freeze;
        return Done(r, "Room03");
    }

    // ============================================================ ROOM 4: the pillow fort (the Shadow, reveal, ending)
    public static string BuildRoom4()
    {
        // The fort was built at toy scale; scale it up for human-sized Clara.
        FromEnvironment(Room4Src, "Room04");
        foreach (var old in UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(old.gameObject);
        StripDemo(out _);
        var envRoot = Group("FortScaled");
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.transform != envRoot && !go.GetComponent<Light>() && !go.GetComponent<UnityEngine.Rendering.Volume>()) go.transform.SetParent(envRoot, true);
        envRoot.localScale = Vector3.one * 2f;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional) l.range *= 2f;
        AddColliders();
        Physics.SyncTransforms();
        var b = WorldBounds();
        Ground(new Vector3(b.center.x, b.center.y, b.min.z + b.size.z * 0.15f), out var spawn, 3f, 40f);
        var r = new Room { root = Group("_Gameplay"), spawn = spawn, yaw = 0f };
        r.open = OpenPoints(spawn, 26f, 1.5f, 2.6f, 0.45f, 1.5f);
        r.player = AddPlayer(spawn, 0f, out r.cam);
        r.director = r.root.gameObject.AddComponent<RoomDirector>();
        AddLookVolume("Room04", 0.9f, 0f, new Color(1f, 0.9f, 0.85f), 0.35f);
        r.director.roomTitle = "Room 4: The Pillow Fort";
        r.director.roomSubtitle = "Not a time. A memory.";
        r.director.music = Clip("Music_Room4_Fort_Lullaby");
        r.director.musicVolume = 0.45f;

        var gatePos = Ahead(r, 6f);
        var keypad = Find("Keypad", "Assets/Keypad", "Prefab");
        var kp = keypad != null ? Spawn(keypad, r.root, gatePos + Vector3.up * 1.2f + r.Right * 1.2f, r.yaw + 180f, 1f) : null;
        foreach (var c in kp ? kp.GetComponentsInChildren<MonoBehaviour>() : new MonoBehaviour[0]) if (c) UnityEngine.Object.DestroyImmediate(c);
        var cardboard = Mat("Cardboard", new Color(0.72f, 0.56f, 0.38f), 0.15f);
        var gate = Group("CardboardGate", r.root);
        gate.position = gatePos;
        Prim(PrimitiveType.Cube, "Gate", gate, gatePos + Vector3.up * 1.5f + r.Fwd * 0.6f, new Vector3(4f, 3f, 0.15f), cardboard, true, new Vector3(0, r.yaw, 0));
        var gateZone = AddZone(r, gatePos, "Password", SizeZone.Need.Any, new Vector3(3f, 2.5f, 1.6f));
        gateZone.door = gate; gateZone.doorOffset = Vector3.down * 3.2f;

        var heart = Ahead(r, 15f);
        var towers = Spread(r.open.Where(p => (p - heart).magnitude < 11f).ToList(), 4, heart, 3.5f)
            .Select((p, i) => AddProp(r, p, "Tower" + (i + 1), "blocks", heart)).ToArray();
        var shadow = AddCharacter(r, "ShadowHuman", heart + r.Fwd * 6f, r.yaw + 180f, 4.5f);
        var bc = (shadow ? shadow : Group("Shadow", r.root).gameObject).AddComponent<Boss>();
        bc.gameObject.AddComponent<Freezable>();
        bc.kind = Boss.Kind.Giant; bc.displayName = "THE SHADOW"; bc.body = bc.transform; bc.arenaCenter = heart; bc.arenaRadius = 11f; bc.attackInterval = 3.6f;
        bc.weakPoints = towers;
        bc.attackSound = Clip("impactSoft_heavy_002"); bc.hurtSound = Clip("Lullaby_Hum3"); bc.defeatSound = Clip("Portal_Whoosh");
        var nook = AddZone(r, Near(r, heart), "ReadingNook", SizeZone.Need.Small, new Vector3(2.5f, 2f, 2.5f));
        Prim(PrimitiveType.Cylinder, "NookGlow", r.root, nook.transform.position + Vector3.up * 0.02f, new Vector3(2.4f, 0.02f, 2.4f), Mat("Nook_Glow", Color.black, 0.5f, 0, new Color(1f, 0.85f, 0.5f) * 1.5f), false);
        var figure = AddCharacter(r, "ShadowHuman", nook.transform.position + r.Fwd * 1.2f, r.yaw, 1f);
        if (figure) figure.SetActive(false);
        var adam = AddCharacter(r, "AdamKid", nook.transform.position - r.Right * 1.5f, r.yaw + 90f, 0.22f);
        if (adam) adam.SetActive(false);

        var wide = ShotAt(r, "Shot_Wide", r.spawn + r.Fwd * 5f, 9f, 3.5f, 20f);
        var onClara = ShotAt(r, "Shot_Clara", r.spawn, 2.2f, 1.55f, 200f);
        var onGate = ShotAt(r, "Shot_Gate", gatePos, 4f, 0.8f, 180f + 10f);
        var onShadow = Shot("Shot_Shadow", r.root, heart - r.Fwd * 10f + Vector3.up * 1.5f, heart + r.Fwd * 6f + Vector3.up * 5f);
        var onNook = ShotAt(r, "Shot_Nook", nook.transform.position, 2.4f, 1.55f, 180f);
        var onFigure = ShotAt(r, "Shot_Figure", nook.transform.position + r.Fwd * 1.2f, 1.6f, 1.55f, 0f);
        r.director.intro = Story("Intro", r.root,
            B("", "Blanket walls. Cushion towers. Fairy lights strung overhead.", 3.6f, wide),
            B("Clara", "Our fort. We built this for his sixth birthday.", 3.4f, onClara),
            B("", "Adam's drawings hang everywhere: \"me and mom\", \"our fort\", \"mom's lab\". The last shows a tall dark figure with Mom's hair.", 5f, onClara));
        r.director.objectives = new Objective[] { gateZone, bc, nook };
        r.director.objectiveHints = new[] { "Go to the cardboard gate.", "Grow with {Grow} and knock down the 4 toy-block towers ({Interact} up close, or land on them). Jump its shockwaves, or freeze it with the Stasis Beam ({UseTool}).", "A gap opened in the blankets. Shrink with {Shrink} and crawl into the reading nook." };
        r.director.objectiveIntros = new[] {
            null,
            Story("Password", r.root, B("", "\"Adam's castle. Password: robot.\"", 3f, onGate), B("Clara", "R... O... B... O... T.", 2.6f, onGate), B("", "The Shadow rises over the fort.", 3f, onShadow), B("Clara", "Give him BACK!", 2.4f, onClara)),
            Story("Gap", r.root, B("", "The Shadow curls around the heart of the fort. A gap opens in the blankets.", 4f, onNook)) };
        r.director.objectiveMusic = new[] { null, Clip("Music_Room4_Shadow_Minor"), Clip("Music_Room4_Fort_Lullaby") };

        var reveal = Story("Reveal", r.root,
            B("", "A figure sits with its back turned, holding their old storybook.", 3.6f, onNook),
            B("", "It turns. It has Clara's face, and empty eyes.", 3.4f, onFigure),
            B("The Shadow", "You already know. You just made yourself forget.", 4f, onFigure),
            B("", "Months ago, her research showed her a vision: Adam, grown, tearing down the world to build his own.", 5f, onFigure),
            B("", "So she took him out of his own time to hide him. Every jump burned away a memory. Her guilt became the Shadow.", 5.4f, onFigure),
            B("Adam", "(tiny) Mom, it's me! Every time you grow, you get darker. I took the cores to stop you!", 5f, onNook),
            B("", "In the clocktower, she chased him down. He held up his robot and called her name. At his size, it was only a squeak.", 5.4f, onNook),
            B("Clara", "...I hurt you. I came all this way to save you, and I hurt you.", 4f, onClara),
            B("", "The only way to undo it is to destroy the device. Time rewinds to that night. She will forget everything. Even the vision.", 5.6f, onClara),
            B("Clara", "(to the Shadow) He was never the danger. I was the one who stopped listening.", 5f, onFigure),
            B("", "She chooses it.", 2.8f, wide));
        reveal.fadeOutAtEnd = true;
        reveal.beats[1].onBeat = new UnityEngine.Events.UnityEvent();
        if (figure) UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(reveal.beats[1].onBeat, figure.SetActive, true);
        reveal.beats[5].onBeat = new UnityEngine.Events.UnityEvent();
        if (adam) UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(reveal.beats[5].onBeat, adam.SetActive, true);
        r.director.outro = reveal;
        r.director.autoAdvance = true;
        Connect(r, "", false);
        r.director.toolsAtStart = Tool.Freeze;
        Save();
        return Done(r, "Room04");
    }

    // ============================================================ ENDING (epilogue)
    public static string BuildEnding()
    {
        FromEnvironment(HomeSrc, "Ending");
        StripDemo(out float yaw);
        AddColliders();
        EnsureLighting(new Color(0.85f, 0.8f, 0.72f), new Color(0.6f, 0.55f, 0.5f), new Color(0.3f, 0.27f, 0.24f), 1.4f, new Color(1f, 0.9f, 0.75f));
        AddLookVolume("Ending", 0.7f, 0.9f, new Color(1f, 0.96f, 0.88f), 0.2f);
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { l.intensity = Mathf.Max(l.intensity, 1.6f); l.color = new Color(1f, 0.93f, 0.8f); }
        RenderSettings.ambientIntensity = 1.2f;
        var b = WorldBounds();
        Ground(FlatLiving, out var center, 0.6f, 3f);
        var root = Group("_Epilogue");
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 45f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
        var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        var clara = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{CharDir}/ClaraHuman.prefab"));
        clara.transform.SetPositionAndRotation(center - right * 0.6f, Quaternion.LookRotation(right));
        var adamP = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharDir}/AdamKid.prefab");
        var adam = adamP ? (GameObject)PrefabUtility.InstantiatePrefab(adamP) : null;
        if (adam) adam.transform.SetPositionAndRotation(center + right * 0.6f, Quaternion.LookRotation(-right));
        var wide = Shot("Shot_Wide", root, center - fwd * 4.5f + Vector3.up * 1.6f, center + Vector3.up * 0.9f);
        var two = Shot("Shot_Two", root, center - fwd * 2.2f + Vector3.up * 1.2f, center + Vector3.up * 1f);
        var onClara = Shot("Shot_Clara", root, center + right * 0.9f - fwd * 1.2f + Vector3.up * 1.5f, clara.transform.position + Vector3.up * 1.55f);
        camGo.transform.SetPositionAndRotation(wide.position, wide.rotation);
        PointLight(root, center + Vector3.up * 2.4f - fwd * 0.8f, new Color(1f, 0.88f, 0.7f), 4f, 9f);
        var credits = Group("Credits", root).gameObject.AddComponent<Credits>();
        var story = Story("Epilogue", root,
            B("", "Morning.", 2.6f, wide),
            B("Adam", "Mom! I finished my robot! Will you watch it walk?", 3.8f, two),
            B("", "This time, she sits down. And she watches.", 4f, two),
            B("", "She remembers nothing. But she hums a lullaby, without knowing why.", 4.6f, onClara),
            B("", "The character forgets. You remember what you did.", 5f, wide));
        story.playOnStart = true;
        story.letterbox = true;
        UnityEditor.Events.UnityEventTools.AddPersistentListener(story.onFinished, credits.Roll);
        var music = new GameObject("EndingMusic").AddComponent<EndingMusic>();
        music.clip = Clip("Music_Ending_SoloPiano");
        Save();
        return "Ending built";
    }
}
