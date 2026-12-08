using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class BuildRoom
{
    const string Root = "Assets/_Game";
    const string Lit = "Universal Render Pipeline/Lit";
    static readonly List<string> log = new List<string>();

    // ---------------------------------------------------------------- 1. URP
    public static string SetupURP()
    {
        log.Clear();
        string rdPath = $"{Root}/Settings/URP_Renderer.asset";
        string rpPath = $"{Root}/Settings/URP_Asset.asset";
        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
        if (rd == null)
        {
            rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rd, rdPath);
        }
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
        if (rp == null)
        {
            rp = UniversalRenderPipelineAsset.Create(rd);
            AssetDatabase.CreateAsset(rp, rpPath);
        }

        var so = new SerializedObject(rp);
        Set(so, "m_SupportsHDR", true);
        Set(so, "m_ShadowDistance", 70f);
        Set(so, "m_MainLightShadowsSupported", true);
        Set(so, "m_MainLightShadowmapResolution", 2048);
        Set(so, "m_AdditionalLightsRenderingMode", 1); // per pixel
        Set(so, "m_AdditionalLightShadowsSupported", true);
        Set(so, "m_AdditionalLightsShadowmapResolution", 2048);
        Set(so, "m_SoftShadowsSupported", true);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);

        GraphicsSettings.defaultRenderPipeline = rp;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = null; // use the default (our URP asset)
        }
        QualitySettings.SetQualityLevel(current, false);

        // Convert every material we own to URP Lit.
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Game", "Assets/Materials" }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m.shader.name == Lit) continue;
            Color c = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float gloss = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.3f;
            m.shader = Shader.Find(Lit);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", gloss);
            EditorUtility.SetDirty(m);
            log.Add("converted " + m.name);
        }
        AssetDatabase.SaveAssets();
        log.Add("postProcessData=" + (rd.postProcessData != null));
        return string.Join("\n", log);
    }

    static void Set(SerializedObject so, string prop, object v)
    {
        var p = so.FindProperty(prop);
        if (p == null) { log.Add("missing " + prop); return; }
        switch (v)
        {
            case bool b: p.boolValue = b; break;
            case int i: if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i; else p.intValue = i; break;
            case float f: p.floatValue = f; break;
        }
    }

    // ---------------------------------------------------------------- 2. Scene
    public static string BuildScene()
    {
        log.Clear();
        var scene = EditorSceneManager.OpenScene($"{Root}/Scenes/Room01_Bedroom.unity", OpenSceneMode.Single);
        foreach (var n in new[] { "Room", "Lighting", "Global Volume" })
        {
            var old = GameObject.Find(n);
            if (old) Object.DestroyImmediate(old);
        }

        var room = new GameObject("Room").transform;

        // Floor (already in scene) and rug
        var floor = GameObject.Find("Floor");
        if (floor == null)
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(3f, 1f, 3f);
        }
        floor.transform.SetParent(room);
        floor.isStatic = true;
        floor.GetComponent<Renderer>().sharedMaterial = Mat("Floor_Wood", new Color(0.36f, 0.24f, 0.16f), 0.25f);
        Box("Rug", room, new Vector3(0f, 0.03f, -3f), new Vector3(12f, 0.06f, 9f), Mat("Rug_Dark", new Color(0.26f, 0.12f, 0.15f), 0.05f));

        // Walls: inner faces at +-15, 15 units high
        var walls = Group("Walls", room);
        var cream = Mat("Wall_Cream", new Color(0.93f, 0.86f, 0.72f), 0.1f);
        Box("Wall_North", walls, new Vector3(0f, 7.5f, 15.5f), new Vector3(32f, 15f, 1f), cream);
        Box("Wall_South", walls, new Vector3(0f, 7.5f, -15.5f), new Vector3(32f, 15f, 1f), cream);
        Box("Wall_West", walls, new Vector3(-15.5f, 7.5f, 0f), new Vector3(1f, 15f, 30f), cream);
        // East wall is built around a window opening (z -4..4, y 4..10)
        Box("Wall_East_Bottom", walls, new Vector3(15.5f, 2f, 0f), new Vector3(1f, 4f, 30f), cream);
        Box("Wall_East_Top", walls, new Vector3(15.5f, 12.5f, 0f), new Vector3(1f, 5f, 30f), cream);
        Box("Wall_East_Left", walls, new Vector3(15.5f, 7f, -9.5f), new Vector3(1f, 6f, 11f), cream);
        Box("Wall_East_Right", walls, new Vector3(15.5f, 7f, 9.5f), new Vector3(1f, 6f, 11f), cream);

        // Window frame
        var window = Group("Window", room);
        var trim = Mat("Trim_White", new Color(0.97f, 0.95f, 0.9f), 0.3f);
        Box("Sill", window, new Vector3(14.8f, 3.9f, 0f), new Vector3(1.6f, 0.3f, 9f), trim);
        Box("Frame_Top", window, new Vector3(15.5f, 10.1f, 0f), new Vector3(1.2f, 0.25f, 8.4f), trim);
        Box("Frame_Left", window, new Vector3(15.5f, 7f, -4.1f), new Vector3(1.2f, 6.4f, 0.25f), trim);
        Box("Frame_Right", window, new Vector3(15.5f, 7f, 4.1f), new Vector3(1.2f, 6.4f, 0.25f), trim);
        Box("Mullion_V", window, new Vector3(15.5f, 7f, 0f), new Vector3(0.3f, 6f, 0.25f), trim);
        Box("Mullion_H", window, new Vector3(15.5f, 7f, 0f), new Vector3(0.3f, 0.25f, 8f), trim);

        // Door (south wall)
        var door = Group("Door", room);
        var woodDark = Mat("Wood_Dark", new Color(0.33f, 0.2f, 0.12f), 0.3f);
        var brass = Mat("Brass", new Color(0.85f, 0.65f, 0.3f), 0.6f, 1f);
        Box("Door_Panel", door, new Vector3(-8f, 5.5f, -14.85f), new Vector3(6f, 11f, 0.3f), woodDark);
        Box("Door_Frame_Top", door, new Vector3(-8f, 11.2f, -14.8f), new Vector3(6.8f, 0.4f, 0.4f), trim);
        Box("Door_Frame_L", door, new Vector3(-11.2f, 5.6f, -14.8f), new Vector3(0.4f, 11.2f, 0.4f), trim);
        Box("Door_Frame_R", door, new Vector3(-4.8f, 5.6f, -14.8f), new Vector3(0.4f, 11.2f, 0.4f), trim);
        Prim("Door_Knob", PrimitiveType.Sphere, door, new Vector3(-5.8f, 5f, -14.45f), Vector3.one * 0.6f, brass);

        // Bed (west wall, north half) - 0.6 gap underneath
        var bed = Group("Bed", room);
        var wood = Mat("Wood_Warm", new Color(0.55f, 0.35f, 0.2f), 0.3f);
        var fabric = Mat("Fabric_Cream", new Color(0.95f, 0.92f, 0.85f), 0.05f);
        var blue = Mat("Bed_Blue", new Color(0.45f, 0.6f, 0.85f), 0.05f);
        float bx = -10.5f, bz = 7.5f;
        foreach (var o in new[] { new Vector2(-4f, -6f), new Vector2(4f, -6f), new Vector2(-4f, 6f), new Vector2(4f, 6f) })
            Box("Bed_Leg", bed, new Vector3(bx + o.x, 0.3f, bz + o.y), new Vector3(0.8f, 0.6f, 0.8f), wood);
        Box("Bed_Frame", bed, new Vector3(bx, 1.1f, bz), new Vector3(9f, 1f, 13f), wood);
        Box("Mattress", bed, new Vector3(bx, 2.5f, bz), new Vector3(8.8f, 1.8f, 12.8f), fabric);
        Box("Blanket", bed, new Vector3(bx, 3.5f, bz - 2f), new Vector3(9.2f, 0.4f, 9f), blue);
        Box("Pillow", bed, new Vector3(bx, 3.9f, bz + 4.8f), new Vector3(6f, 1f, 2.4f), fabric);
        Box("Headboard", bed, new Vector3(bx, 4f, 14.6f), new Vector3(9.4f, 8f, 0.6f), wood);

        // Bookshelf (north wall)
        var shelf = Group("Bookshelf", room);
        float sx = 6f, sz = 13.5f;
        Box("Side_L", shelf, new Vector3(sx - 3.75f, 6f, sz), new Vector3(0.5f, 12f, 3f), wood);
        Box("Side_R", shelf, new Vector3(sx + 3.75f, 6f, sz), new Vector3(0.5f, 12f, 3f), wood);
        Box("Back", shelf, new Vector3(sx, 6f, 14.85f), new Vector3(8f, 12f, 0.3f), woodDark);
        float[] shelfY = { 0.2f, 3f, 6f, 9f, 11.8f };
        foreach (var y in shelfY)
            Box("Shelf", shelf, new Vector3(sx, y, sz), new Vector3(7f, 0.4f, 3f), wood);
        var bookMats = new[] {
            Mat("Book_Red", new Color(0.7f, 0.22f, 0.2f), 0.2f), Mat("Book_Green", new Color(0.3f, 0.5f, 0.35f), 0.2f),
            Mat("Book_Navy", new Color(0.2f, 0.25f, 0.45f), 0.2f), Mat("Book_Mustard", new Color(0.85f, 0.65f, 0.25f), 0.2f) };
        var rng = new System.Random(7);
        for (int s = 0; s < 3; s++)
        {
            float x = sx - 3.2f, baseY = shelfY[s] + 0.2f;
            while (x < sx + 2.6f)
            {
                float w = 0.35f + (float)rng.NextDouble() * 0.35f, h = 1.6f + (float)rng.NextDouble() * 0.9f;
                Box("Book", shelf, new Vector3(x + w / 2f, baseY + h / 2f, sz + 0.2f), new Vector3(w, h, 2f), bookMats[rng.Next(bookMats.Length)]);
                x += w + 0.05f;
            }
        }

        // Desk with lamp (south wall, east side)
        var desk = Group("Desk", room);
        float dx = 8f, dz = -12f;
        foreach (var o in new[] { new Vector2(-4.5f, -2.5f), new Vector2(4.5f, -2.5f), new Vector2(-4.5f, 2.5f), new Vector2(4.5f, 2.5f) })
            Box("Desk_Leg", desk, new Vector3(dx + o.x, 2.8f, dz + o.y), new Vector3(0.5f, 5.6f, 0.5f), wood);
        Box("Desk_Top", desk, new Vector3(dx, 5.8f, dz), new Vector3(10f, 0.4f, 6f), wood);
        var lamp = Group("Lamp", desk);
        float lx = dx - 2.5f, lz = dz - 1f;
        Prim("Lamp_Base", PrimitiveType.Cylinder, lamp, new Vector3(lx, 6.1f, lz), new Vector3(1.4f, 0.1f, 1.4f), brass);
        Prim("Lamp_Pole", PrimitiveType.Cylinder, lamp, new Vector3(lx, 7.4f, lz), new Vector3(0.15f, 1.2f, 0.15f), brass);
        var shadeMat = Mat("Lamp_Shade", new Color(1f, 0.85f, 0.6f), 0.1f);
        shadeMat.EnableKeyword("_EMISSION");
        shadeMat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * 2.5f);
        shadeMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        var shade = Prim("Lamp_Shade", PrimitiveType.Cylinder, lamp, new Vector3(lx, 8.8f, lz), new Vector3(2f, 0.6f, 2f), shadeMat);
        shade.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        // Desk Lamp light lives under Lighting (below) but sits here.
        Vector3 lampLightPos = new Vector3(lx, 7.9f, lz);

        // Toys
        var toys = Group("Toys", room);
        Box("ToyBlock_Red", toys, new Vector3(-3f, 0.75f, -6f), Vector3.one * 1.5f, Mat("Toy_Red", new Color(0.85f, 0.25f, 0.2f), 0.4f));
        Box("ToyBlock_Yellow", toys, new Vector3(-1.2f, 0.75f, -6.5f), Vector3.one * 1.5f, Mat("Toy_Yellow", new Color(0.95f, 0.78f, 0.25f), 0.4f), 20f);
        Box("ToyBlock_Blue", toys, new Vector3(-2.3f, 2.25f, -6.2f), Vector3.one * 1.5f, Mat("Toy_Blue", new Color(0.25f, 0.45f, 0.85f), 0.4f), 10f);
        Box("ToyBlock_Green", toys, new Vector3(5f, 0.75f, 3f), Vector3.one * 1.5f, Mat("Toy_Green", new Color(0.35f, 0.7f, 0.4f), 0.4f), -15f);
        Box("Book_Floor", toys, new Vector3(3.5f, 0.2f, -6f), new Vector3(2.4f, 0.4f, 1.7f), bookMats[0], 30f);

        // ------------------------------------------------------------ Lighting
        var lighting = new GameObject("Lighting").transform;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.17f, 0.2f, 0.38f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.fog = false;

        var moonGO = GameObject.Find("Directional Light") ?? GameObject.Find("Moonlight") ?? new GameObject("Moonlight");
        moonGO.name = "Moonlight";
        moonGO.transform.SetParent(lighting);
        var moon = moonGO.GetComponent<Light>();
        if (moon == null) moon = moonGO.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.6f, 0.7f, 1f);
        moon.intensity = 0.9f;
        moon.shadows = LightShadows.Soft;
        moonGO.transform.rotation = Quaternion.Euler(28f, -90f, 0f); // from the east window, angled down

        var lampLightGO = new GameObject("DeskLamp_Light");
        lampLightGO.transform.SetParent(lighting);
        lampLightGO.transform.position = lampLightPos;
        var lampLight = lampLightGO.AddComponent<Light>();
        lampLight.type = LightType.Point;
        lampLight.color = new Color(1f, 0.6f, 0.3f);
        lampLight.intensity = 60f;
        lampLight.range = 35f;
        lampLight.shadows = LightShadows.Soft;

        // ------------------------------------------------------------ Post-processing
        string profilePath = $"{Root}/Settings/Room01_VolumeProfile.asset";
        AssetDatabase.DeleteAsset(profilePath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, profilePath);
        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.6f); bloom.threshold.Override(1f); bloom.scatter.Override(0.7f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f); vignette.smoothness.Override(0.45f);
        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.Neutral);
        var wb = profile.Add<WhiteBalance>(true);
        wb.temperature.Override(15f);
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.3f); ca.contrast.Override(8f); ca.saturation.Override(5f);
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);

        var volGO = new GameObject("Global Volume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;

        // ------------------------------------------------------------ Camera + player
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.09f);
        cam.allowHDR = true;
        var camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        var player = GameObject.Find("Player");
        player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -3f), Quaternion.identity);
        if (player.transform.Find("Glow") == null)
        {
            // Soft personal light so the robot always reads against the dark room.
            var glow = new GameObject("Glow");
            glow.transform.SetParent(player.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.6f, -0.8f);
            var gl = glow.AddComponent<Light>();
            gl.type = LightType.Point;
            gl.color = new Color(1f, 0.85f, 0.65f);
            gl.intensity = 1.5f;
            gl.range = 3.5f;
            gl.shadows = LightShadows.None;
            PrefabUtility.ApplyPrefabInstance(player, InteractionMode.AutomatedAction);
        }
        cam.transform.position = player.transform.position + new Vector3(0f, 2f, -4f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "built Room01_Bedroom\n" + string.Join("\n", log);
    }

    // ---------------------------------------------------------------- helpers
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
            // Default cylinder collider is a capsule; use the real shape instead.
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<MeshCollider>().convex = true;
        }
        go.isStatic = true;
        return go;
    }

    static Material Mat(string name, Color c, float smoothness, float metallic = 0f)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(Lit));
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.shader.name != Lit) m.shader = Shader.Find(Lit);
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return m;
    }
}

