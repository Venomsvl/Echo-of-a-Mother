using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

// Builds Assets/_Game/Scenes/Room02_PillowFort.unity: a cozy pillow fort at dusk.
// Re-run to rebuild from scratch.
public static class BuildPillowFort
{
    const string Root = "Assets/_Game";
    const string Lit = "Universal Render Pipeline/Lit";
    const string ScenePath = Root + "/Scenes/Room02_PillowFort.unity";
    static System.Random rng;

    public static string All()
    {
        rng = new System.Random(11);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var fort = new GameObject("Fort").transform;

        // ---------------- palette
        var navy = Mat("Fort_TentNavy", new Color(0.16f, 0.17f, 0.45f), 0.1f);
        var fold = Mat("Fort_TentFold", new Color(0.26f, 0.27f, 0.62f), 0.1f);
        var lavender = Mat("Fort_Lavender", new Color(0.68f, 0.62f, 0.88f), 0.15f);
        var periwinkle = Mat("Fort_Periwinkle", new Color(0.46f, 0.47f, 0.88f), 0.15f);
        var pink = Mat("Fort_Pink", new Color(0.88f, 0.6f, 0.82f), 0.15f);
        var violet = Mat("Fort_Violet", new Color(0.5f, 0.36f, 0.78f), 0.15f);
        var quilt = Mat("Fort_Quilt", new Color(0.8f, 0.74f, 0.9f), 0.1f);
        var floorMat = Mat("Fort_FloorMattress", new Color(0.56f, 0.5f, 0.78f), 0.1f);
        var orange = Mat("Fort_CushionOrange", new Color(0.95f, 0.55f, 0.3f), 0.15f);
        var rose = Mat("Fort_CushionRose", new Color(0.92f, 0.5f, 0.62f), 0.15f);
        var curtain = Mat("Fort_Curtain", new Color(0.42f, 0.36f, 0.78f), 0.1f);
        var beige = Mat("Fort_Beige", new Color(0.85f, 0.8f, 0.7f), 0.3f);
        var darkPlastic = Mat("Fort_DarkPlastic", new Color(0.12f, 0.1f, 0.15f), 0.5f);
        var red = Mat("Toy_Red", new Color(0.85f, 0.25f, 0.2f), 0.4f);
        var brass = Mat("Brass", new Color(0.85f, 0.65f, 0.3f), 0.6f, 1f);
        var white = Mat("Fort_White", new Color(0.95f, 0.93f, 0.9f), 0.4f);
        var cableYellow = Mat("Fort_CableYellow", new Color(0.95f, 0.78f, 0.3f), 0.4f);
        var cableCream = Mat("Fort_CableCream", new Color(0.95f, 0.9f, 0.8f), 0.4f);
        var screen = Glow("Fort_Screen", new Color(0.45f, 0.75f, 1f), 1.1f);
        var lava = Glow("Fort_Lava", new Color(1f, 0.32f, 0.08f), 1.8f);
        var dome = Glow("Fort_ProjectorDome", new Color(0.55f, 0.25f, 1f), 1.6f);
        var sunMat = Glow("Fort_SunPlanet", new Color(1f, 0.68f, 0.35f), 2.2f);
        var skyLow = Glow("Fort_SkySunset", new Color(1f, 0.5f, 0.28f), 1.3f);
        var skyHigh = Glow("Fort_SkyDusk", new Color(0.85f, 0.38f, 0.55f), 0.9f);
        var star = Glow("Fort_Star", new Color(0.85f, 0.8f, 1f), 3f);

        // ---------------- floor: one big mattress (top at y = 0.5)
        Box("Floor_Mattress", fort, new Vector3(0f, 0.25f, 0f), new Vector3(26f, 0.5f, 30f), floorMat);

        // ---------------- side walls: stacked mattresses, 8 units tall
        var walls = Group("Walls", fort);
        Material[] stackMats = { lavender, periwinkle, pink, violet, quilt };
        for (int i = 0; i < 5; i++)
        {
            float y = 0.8f + 1.6f * i;
            Box("Stack_L" + i, walls, new Vector3(-13.2f + J(0.4f), y, J(0.5f)), new Vector3(3.2f, 1.5f, 28f), stackMats[i % 5], J(1.5f));
            Box("Stack_R" + i, walls, new Vector3(13.2f + J(0.4f), y, J(0.5f)), new Vector3(3.2f, 1.5f, 28f), stackMats[(i + 2) % 5], J(1.5f));
            Box("Stack_Front" + i, walls, new Vector3(J(0.3f), y, -14.6f + J(0.3f)), new Vector3(24f, 1.5f, 3f), stackMats[(i + 1) % 5], J(1f));
            // back wall leaves an opening between x = -4 and 4
            Box("Stack_BackL" + i, walls, new Vector3(-8.2f + J(0.2f), y, 14.6f), new Vector3(8.4f, 1.5f, 3f), stackMats[(i + 3) % 5], J(1f));
            Box("Stack_BackR" + i, walls, new Vector3(8.2f + J(0.2f), y, 14.6f), new Vector3(8.4f, 1.5f, 3f), stackMats[(i + 4) % 5], J(1f));
        }
        // bolster pillows resting on top of the side stacks
        Roll("Bolster_L", walls, new Vector3(-11.6f, 8.6f, -4f), 1.3f, 10f, lavender);
        Roll("Bolster_R", walls, new Vector3(11.6f, 8.6f, 5f), 1.3f, 10f, pink);
        // fabric above the opening
        Box("Gable_Top", walls, new Vector3(0f, 15f, 15.2f), new Vector3(8.4f, 6f, 0.4f), navy);
        Box("Gable_L", walls, new Vector3(-8.2f, 13f, 15.2f), new Vector3(8.4f, 10f, 0.4f), navy);
        Box("Gable_R", walls, new Vector3(8.2f, 13f, 15.2f), new Vector3(8.4f, 10f, 0.4f), navy);

        // ---------------- tent roof: two slanted blanket slabs meeting at a ridge (y = 18)
        var tent = Group("Tent", fort);
        float slope = Mathf.Atan2(10f, 13f) * Mathf.Rad2Deg;
        Box("Tent_L", tent, new Vector3(-6.5f, 13f, 0f), new Vector3(16.8f, 0.3f, 31f), navy).transform.rotation = Quaternion.Euler(0, 0, slope);
        Box("Tent_R", tent, new Vector3(6.5f, 13f, 0f), new Vector3(16.8f, 0.3f, 31f), navy).transform.rotation = Quaternion.Euler(0, 0, -slope);
        for (float z = -13f; z <= 13f; z += 3.25f) // soft folds running down the fabric
        {
            Seg("Fold_L", tent, new Vector3(-0.3f, 17.6f, z), new Vector3(-12.6f, 8.1f, z + J(0.8f)), 0.35f, fold);
            Seg("Fold_R", tent, new Vector3(0.3f, 17.6f, z), new Vector3(12.6f, 8.1f, z + J(0.8f)), 0.35f, fold);
        }

        // ---------------- back opening: curtains and a sunset outside
        var opening = Group("Opening", fort);
        foreach (float x in new[] { -4.6f, -5.4f, -6.1f, 4.6f, 5.4f, 6.1f })
            Prim("Curtain", PrimitiveType.Capsule, opening, new Vector3(x, 6.5f, 13f), new Vector3(0.9f, 6.2f, 0.9f), curtain);
        Box("Ledge_Outside", opening, new Vector3(0f, 0.25f, 18f), new Vector3(10f, 0.5f, 6f), quilt);
        NoShadow(Box("Sky_Low", opening, new Vector3(0f, 6f, 23f), new Vector3(40f, 12f, 0.5f), skyLow));
        NoShadow(Box("Sky_High", opening, new Vector3(0f, 20f, 23f), new Vector3(40f, 16f, 0.5f), skyHigh));

        var sunDisk = NoShadow(Prim("Sun_Disk", PrimitiveType.Sphere, opening, new Vector3(1.5f, 4.5f, 22.4f), Vector3.one * 4.5f, Glow("Fort_SunDisk", new Color(1f, 0.78f, 0.45f), 3f)));
        Object.DestroyImmediate(sunDisk.GetComponent<Collider>());

        // ---------------- computer corner (back-left raised mattress)
        var corner = Group("ComputerCorner", fort);
        Box("Platform", corner, new Vector3(-6.5f, 1.5f, 8f), new Vector3(9f, 2f, 8f), quilt);
        Box("Step_Cushion", corner, new Vector3(-2.2f, 0.95f, 3.2f), new Vector3(3f, 0.9f, 3f), rose, 12f);
        Box("Monitor", corner, new Vector3(-6.5f, 3.8f, 9.6f), new Vector3(3.4f, 2.6f, 2.6f), beige);
        NoShadow(Box("Monitor_Screen", corner, new Vector3(-6.5f, 3.85f, 8.27f), new Vector3(2.6f, 1.9f, 0.08f), screen));
        Box("Keyboard", corner, new Vector3(-6.5f, 2.65f, 7.2f), new Vector3(3.6f, 0.3f, 1.3f), beige);
        foreach (var jx in new[] { -9.2f, -3.8f })
        {
            Box("Joystick_Base", corner, new Vector3(jx, 2.65f, 6.6f), new Vector3(0.7f, 0.3f, 0.7f), darkPlastic, J(20f));
            Prim("Joystick_Stick", PrimitiveType.Cylinder, corner, new Vector3(jx, 3.05f, 6.6f), new Vector3(0.1f, 0.25f, 0.1f), darkPlastic);
            Prim("Joystick_Knob", PrimitiveType.Sphere, corner, new Vector3(jx, 3.32f, 6.6f), Vector3.one * 0.22f, red);
        }

        // ---------------- lava lamp + toy box on a cushion (back-right)
        var right = Group("LavaCorner", fort);
        Box("Cushion", right, new Vector3(5.5f, 1f, 8f), new Vector3(6f, 1f, 4.5f), lavender, -6f);
        Prim("Lava_Base", PrimitiveType.Cylinder, right, new Vector3(3.6f, 1.85f, 8.4f), new Vector3(0.9f, 0.35f, 0.9f), darkPlastic);
        NoShadow(Prim("Lava_Glass", PrimitiveType.Cylinder, right, new Vector3(3.6f, 3.1f, 8.4f), new Vector3(0.6f, 0.9f, 0.6f), lava));
        Prim("Lava_Cap", PrimitiveType.Cylinder, right, new Vector3(3.6f, 4.1f, 8.4f), new Vector3(0.45f, 0.1f, 0.45f), darkPlastic);
        Box("ToyBox", right, new Vector3(6.8f, 3.1f, 8.8f), new Vector3(3f, 3.2f, 1.3f), violet, -10f);

        // ---------------- star projector (front-right, on the floor)
        var proj = Group("StarProjector", fort);
        Prim("Projector_Base", PrimitiveType.Cylinder, proj, new Vector3(7f, 0.75f, -2f), new Vector3(1.8f, 0.25f, 1.8f), pink);
        NoShadow(Prim("Projector_Dome", PrimitiveType.Sphere, proj, new Vector3(7f, 1.3f, -2f), Vector3.one * 1.7f, dome));
        // projected stars on the tent (no colliders)
        var stars = Group("ProjectedStars", tent);
        for (int i = 0; i < 70; i++)
        {
            bool leftSide = rng.NextDouble() < 0.55;
            float t = 0.1f + (float)rng.NextDouble() * 0.85f;
            float z = -14f + (float)rng.NextDouble() * 28f;
            float x = (leftSide ? -1f : 1f) * (13f - 13f * t);
            float y = 8f + 10f * t;
            Vector3 inward = new Vector3(leftSide ? 0.61f : -0.61f, -0.79f, 0f) * 0.2f;
            var s = Prim("Star", PrimitiveType.Sphere, stars, new Vector3(x, y, z) + inward, Vector3.one * (0.08f + (float)rng.NextDouble() * 0.14f), star);
            Object.DestroyImmediate(s.GetComponent<Collider>());
            NoShadow(s);
        }

        // ---------------- planet mobile hanging from the ridge
        var mobile = Group("PlanetMobile", fort);
        Vector3 hub = new Vector3(0f, 13.5f, 8f);
        Seg("Mobile_Hanger", mobile, new Vector3(0f, 17.9f, 8f), hub, 0.06f, brass, false);
        Seg("Mobile_RodX", mobile, hub + Vector3.left * 6f, hub + Vector3.right * 6f, 0.1f, brass, false);
        Seg("Mobile_RodZ", mobile, hub + Vector3.back * 4f, hub + Vector3.forward * 4f, 0.1f, brass, false);
        var planets = new (Vector3 pos, float size, Material m, string name)[]
        {
            (new Vector3(-3f, 10.2f, 8f), 2.6f, sunMat, "Planet_Sun"),
            (new Vector3(4.2f, 10.8f, 8f), 2.2f, Mat("Fort_PlanetOrange", new Color(0.9f, 0.55f, 0.25f), 0.3f), "Planet_Ringed"),
            (new Vector3(6f, 11.8f, 8f), 1.0f, Mat("Fort_PlanetTeal", new Color(0.2f, 0.6f, 0.62f), 0.3f), "Planet_Teal"),
            (new Vector3(-6f, 11.9f, 8f), 0.8f, lavender, "Planet_Lavender"),
            (new Vector3(0f, 11.4f, 4f), 0.9f, pink, "Planet_Pink"),
            (new Vector3(0f, 12f, 12f), 0.7f, Mat("Fort_PlanetYellow", new Color(0.95f, 0.85f, 0.4f), 0.3f), "Planet_Yellow"),
        };
        foreach (var pl in planets)
        {
            Seg(pl.name + "_String", mobile, new Vector3(pl.pos.x, hub.y, pl.pos.z), pl.pos + Vector3.up * pl.size * 0.5f, 0.03f, white, false);
            var go = Prim(pl.name, PrimitiveType.Sphere, mobile, pl.pos, Vector3.one * pl.size, pl.m);
            if (pl.m == sunMat) NoShadow(go);
        }
        var ring = Prim("Planet_Ring", PrimitiveType.Cylinder, mobile, planets[1].pos, new Vector3(3.8f, 0.02f, 3.8f), brass);
        ring.transform.rotation = Quaternion.Euler(18f, 0f, 12f);
        Object.DestroyImmediate(ring.GetComponent<Collider>());

        // ---------------- floor clutter: cushions, power strip, cables
        var clutter = Group("Clutter", fort);
        Box("Cushion_Orange", clutter, new Vector3(-7.5f, 1.1f, -8f), new Vector3(6f, 1.2f, 5f), orange, 10f);
        Box("Cushion_Rose", clutter, new Vector3(6.5f, 1f, -9f), new Vector3(5f, 1f, 4f), rose, -15f);
        Roll("Pillow_Roll", clutter, new Vector3(-9f, 1.2f, 0f), 1.4f, 6f, periwinkle);
        var strip = Box("PowerStrip", clutter, new Vector3(-1.5f, 0.65f, -9f), new Vector3(3f, 0.3f, 0.9f), white, 15f);
        Box("Plug_A", clutter, strip.transform.TransformPoint(new Vector3(-0.2f, 1.2f, 0f)), new Vector3(0.5f, 0.45f, 0.6f), cableCream, 15f);
        Box("Plug_B", clutter, strip.transform.TransformPoint(new Vector3(0.15f, 1.2f, 0f)), new Vector3(0.5f, 0.45f, 0.6f), cableYellow, 15f);
        Cable("Cable_ToComputer", clutter, strip.transform.TransformPoint(new Vector3(-0.2f, 1.2f, 0f)), new Vector3(-6f, 0.6f, -2f), new Vector3(-3.5f, 0.6f, 3.6f), cableCream);
        Cable("Cable_ToLamp", clutter, strip.transform.TransformPoint(new Vector3(0.15f, 1.2f, 0f)), new Vector3(4f, 0.6f, -4f), new Vector3(3f, 0.6f, 5.6f), cableYellow);

        // ---------------- lighting
        var lighting = new GameObject("Lighting").transform;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.24f, 0.17f, 0.4f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.35f, 0.24f, 0.5f);
        RenderSettings.fogDensity = 0.012f;

        var fill = GameObject.Find("Directional Light");
        fill.name = "Fill_Lavender";
        fill.transform.SetParent(lighting);
        fill.transform.rotation = Quaternion.Euler(40f, 160f, 0f);
        var fl = fill.GetComponent<Light>();
        fl.color = new Color(0.65f, 0.55f, 1f);
        fl.intensity = 0.25f;
        fl.shadows = LightShadows.None;

        AddLight("Sunset_Spot", lighting, new Vector3(0f, 10f, 19f), LightType.Spot, new Color(1f, 0.6f, 0.4f), 900f, 70f, LightShadows.Soft)
            .transform.LookAt(new Vector3(0f, 0.5f, -4f));
        AddLight("SunPlanet_Light", lighting, planets[0].pos, LightType.Point, new Color(1f, 0.7f, 0.45f), 45f, 20f, LightShadows.Soft);
        AddLight("LavaLamp_Light", lighting, new Vector3(3.6f, 3.1f, 7.9f), LightType.Point, new Color(1f, 0.4f, 0.15f), 14f, 9f, LightShadows.None);
        AddLight("Projector_Light", lighting, new Vector3(7f, 2.4f, -2f), LightType.Point, new Color(0.6f, 0.3f, 1f), 35f, 16f, LightShadows.Soft);
        AddLight("Screen_Light", lighting, new Vector3(-6.5f, 3.85f, 7.6f), LightType.Point, new Color(0.5f, 0.75f, 1f), 6f, 7f, LightShadows.None);

        // ---------------- post-processing
        string profilePath = $"{Root}/Settings/Room02_VolumeProfile.asset";
        AssetDatabase.DeleteAsset(profilePath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, profilePath);
        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(1.1f); bloom.threshold.Override(0.9f); bloom.scatter.Override(0.75f);
        bloom.tint.Override(new Color(1f, 0.85f, 0.9f));
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f); vignette.smoothness.Override(0.5f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var split = profile.Add<SplitToning>(true);
        split.shadows.Override(new Color(0.45f, 0.35f, 0.85f));
        split.highlights.Override(new Color(1f, 0.72f, 0.55f));
        var wb = profile.Add<WhiteBalance>(true);
        wb.temperature.Override(8f); wb.tint.Override(8f);
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.1f); ca.contrast.Override(16f); ca.saturation.Override(15f);
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);
        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;

        // ---------------- player + camera
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Player.prefab");
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.SetPositionAndRotation(new Vector3(0f, 0.55f, -6f), Quaternion.identity);
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.06f, 0.16f);
        cam.nearClipPlane = 0.05f;
        cam.allowHDR = true;
        var camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        cam.transform.position = player.transform.position + new Vector3(0f, 2f, -4f);
        cam.gameObject.AddComponent<ThirdPersonCamera>().target = player.transform;
        player.GetComponent<PlayerController>().cameraTransform = cam.transform;

        // Round off every box so nothing looks cubey.
        SoftenEdges.SoftenScene($"{Root}/Meshes/Room02_PillowFort_Rounded.asset");

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        return "Built " + ScenePath;
    }

    // ---------------- helpers
    static float J(float amount) => ((float)rng.NextDouble() * 2f - 1f) * amount;

    static Transform Group(string name, Transform parent)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, float yRot = 0f)
    {
        var go = Prim(name, PrimitiveType.Cube, parent, pos, size, m);
        go.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        return go;
    }

    // A long pillow lying along the Z axis.
    static void Roll(string name, Transform parent, Vector3 pos, float thickness, float length, Material m)
    {
        var go = Prim(name, PrimitiveType.Capsule, parent, pos, new Vector3(thickness, length / 2f, thickness), m);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // A thin cylinder from a to b.
    static GameObject Seg(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material m, bool collider = true)
    {
        Vector3 d = b - a;
        var go = Prim(name, PrimitiveType.Cylinder, parent, (a + b) / 2f, new Vector3(thickness, d.magnitude / 2f, thickness), m);
        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // A cable lying on the floor, following a quadratic curve. No colliders so it never trips the player.
    static void Cable(string name, Transform parent, Vector3 start, Vector3 control, Vector3 end, Material m)
    {
        var g = Group(name, parent);
        Vector3 prev = start;
        for (int i = 1; i <= 14; i++)
        {
            float t = i / 14f;
            Vector3 p = (1 - t) * (1 - t) * start + 2 * (1 - t) * t * control + t * t * end;
            if (i > 1) p.y = 0.6f;
            Seg("Seg", g, prev, p, 0.22f, m, false);
            prev = p;
        }
    }

    static GameObject Prim(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (type == PrimitiveType.Cylinder)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<MeshCollider>().convex = true;
        }
        go.isStatic = true;
        return go;
    }

    static GameObject NoShadow(GameObject go)
    {
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static Light AddLight(string name, Transform parent, Vector3 pos, LightType type, Color c, float intensity, float rangeOrAngle, LightShadows shadows)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = type;
        l.color = c;
        l.intensity = intensity;
        l.shadows = shadows;
        if (type == LightType.Spot) { l.spotAngle = rangeOrAngle; l.innerSpotAngle = rangeOrAngle * 0.5f; l.range = 60f; }
        else l.range = rangeOrAngle;
        return l;
    }

    static Material Mat(string name, Color c, float smoothness, float metallic = 0f)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(Lit)); AssetDatabase.CreateAsset(m, path); }
        if (m.shader.name != Lit) m.shader = Shader.Find(Lit);
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Glow(string name, Color c, float strength)
    {
        var m = Mat(name, c, 0.3f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * strength);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return m;
    }
}

