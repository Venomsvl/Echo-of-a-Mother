using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Shared helpers for GameBuilder: turning an asset pack's demo scene into a playable level,
/// finding open floor, making materials/primitives, and loading assets by name.
/// </summary>
public static class BuildKit
{
    public const string SceneDir = "Assets/_Game/Scenes/Game";
    public const string GenDir = "Assets/_Game/Generated";

    // ------------------------------------------------------------ scenes
    public static Scene FromEnvironment(string sourceScene, string name)
    {
        if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Game");
        Scene s;
        if (!string.IsNullOrEmpty(sourceScene) && AssetDatabase.LoadAssetAtPath<SceneAsset>(sourceScene))
            s = EditorSceneManager.OpenScene(sourceScene, OpenSceneMode.Single);
        else
            s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(s, $"{SceneDir}/{name}.unity");
        return s;
    }

    /// <summary>Copied demo scenes lose their baked ambient probe; give every room a readable trilight ambient and a sun if it has none.</summary>
    public static void EnsureLighting(Color sky, Color equator, Color ground, float sunIntensity = 1.1f, Color? sunColor = null)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = sky;
        RenderSettings.ambientEquatorColor = equator;
        RenderSettings.ambientGroundColor = ground;
        RenderSettings.reflectionIntensity = 1f;
        if (!Object.FindObjectsByType<Light>().Any(l => l.type == LightType.Directional && l.enabled))
        {
            var g = new GameObject("Sun");
            g.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var l = g.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = sunIntensity; l.color = sunColor ?? new Color(1f, 0.95f, 0.88f);
            l.shadows = LightShadows.Soft; l.shadowStrength = 0.8f;
        }
    }

    public static void Save() => EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

    /// <summary>Removes the demo scene's cameras/players/controllers and returns where the demo player stood.</summary>
    public static Vector3? StripDemo(out float yaw)
    {
        yaw = 0f;
        Vector3? spawn = null;
        var kill = new HashSet<GameObject>();
        foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(t => t.gameObject))
        {
            bool isCam = go.GetComponent<Camera>() || go.GetComponent<AudioListener>();
            bool isCtrl = go.GetComponent<CharacterController>() ||
                          go.GetComponents<MonoBehaviour>().Any(m => m && Regex(m.GetType().Name));
            if (!isCam && !isCtrl) continue;
            if (isCtrl && go.GetComponent<CharacterController>() && spawn == null) { spawn = go.transform.position; yaw = go.transform.eulerAngles.y; }
            if (isCam && spawn == null) { spawn = go.transform.position; yaw = go.transform.eulerAngles.y; }
            var root = go.transform;
            // Remove the whole rig if it is a small hierarchy (player + camera), otherwise just this object.
            while (root.parent && root.parent.GetComponentsInChildren<Renderer>(true).Length < 15 && !root.parent.name.ToLower().Contains("environment")) root = root.parent;
            kill.Add(root.gameObject);
        }
        foreach (var k in kill) if (k) Object.DestroyImmediate(k);
        foreach (var es in Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(es.gameObject);
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c && c.renderMode != RenderMode.WorldSpace) Object.DestroyImmediate(c.gameObject);
        return spawn;
    }

    static bool Regex(string typeName)
    {
        string n = typeName.ToLowerInvariant();
        return n.Contains("firstperson") || n.Contains("thirdperson") || n.Contains("fpscontroller") || n.Contains("playercontroller")
            || n.Contains("playermovement") || n.Contains("cameracontroller") || n.Contains("freecam") || n.Contains("flycam") || n.Contains("mouselook")
            || n.Contains("democamera") || n.Contains("orbit");
    }

    /// <summary>Gives every visible static mesh a collider so Clara can walk on it (foliage excluded).</summary>
    public static int AddColliders()
    {
        int n = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var go = mf.gameObject;
            if (!mf.sharedMesh || go.GetComponentInParent<Collider>() || go.GetComponent<Collider>()) continue;
            if (!go.GetComponent<MeshRenderer>()) continue;
            string name = (go.name + " " + (go.transform.parent ? go.transform.parent.name : "")).ToLowerInvariant();
            if (name.Contains("grass") || name.Contains("flower") || name.Contains("reed") || name.Contains("leaf") || name.Contains("leaves")
                || name.Contains("dandelion") || name.Contains("fx") || name.Contains("particle") || name.Contains("light") || name.Contains("water")
                || name.Contains("glass") || name.Contains("cable") || name.Contains("wire")) continue;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            n++;
        }
        Physics.SyncTransforms();
        return n;
    }

    public static Bounds WorldBounds()
    {
        var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 20);
        // Median-ish bounds: ignore huge skyboxes/terrains by using the central 90% of renderer centers.
        var xs = rs.Select(r => r.bounds.center.x).OrderBy(v => v).ToArray();
        var ys = rs.Select(r => r.bounds.center.y).OrderBy(v => v).ToArray();
        var zs = rs.Select(r => r.bounds.center.z).OrderBy(v => v).ToArray();
        int lo = (int)(xs.Length * 0.05f), hi = Mathf.Max(lo, (int)(xs.Length * 0.95f) - 1);
        var min = new Vector3(xs[lo], ys[lo], zs[lo]);
        var max = new Vector3(xs[hi], ys[hi], zs[hi]);
        var b = new Bounds((min + max) / 2, max - min);
        return b;
    }

    /// <summary>Ground point under p (searching downward from a little above it).</summary>
    public static bool Ground(Vector3 p, out Vector3 hitPoint, float above = 2.5f, float depth = 30f)
    {
        if (Physics.Raycast(p + Vector3.up * above, Vector3.down, out var hit, depth, ~0, QueryTriggerInteraction.Ignore))
        { hitPoint = hit.point; return true; }
        hitPoint = p;
        return false;
    }

    /// <summary>Walkable open points around a centre: flat-ish floor near the given height with headroom.</summary>
    public static List<Vector3> OpenPoints(Vector3 center, float radius, float step, float headroom, float radiusClear, float maxStep = 0.6f)
    {
        var list = new List<Vector3>();
        for (float x = -radius; x <= radius; x += step)
            for (float z = -radius; z <= radius; z += step)
            {
                var p = center + new Vector3(x, 0, z);
                if (new Vector2(x, z).magnitude > radius) continue;
                if (!Physics.Raycast(p + Vector3.up * (headroom * 0.5f + 0.5f), Vector3.down, out var hit, headroom + 4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(hit.point.y - center.y) > maxStep || hit.normal.y < 0.85f) continue;
                var bottom = hit.point + Vector3.up * (radiusClear + 0.05f);
                var top = hit.point + Vector3.up * Mathf.Max(radiusClear + 0.06f, headroom - radiusClear);
                if (Physics.CheckCapsule(bottom, top, radiusClear, ~0, QueryTriggerInteraction.Ignore)) continue;
                list.Add(hit.point);
            }
        return list;
    }

    /// <summary>Picks k points from a set that are spread far apart (and at least minFromCenter away).</summary>
    public static List<Vector3> Spread(List<Vector3> pts, int k, Vector3 avoid, float minFromAvoid)
    {
        var pool = pts.Where(p => Flat(p - avoid) >= minFromAvoid).ToList();
        if (pool.Count == 0) pool = new List<Vector3>(pts);
        var chosen = new List<Vector3>();
        if (pool.Count == 0) return chosen;
        chosen.Add(pool.OrderByDescending(p => Flat(p - avoid)).Skip(pool.Count / 3).First());
        while (chosen.Count < k && chosen.Count < pool.Count)
            chosen.Add(pool.OrderByDescending(p => chosen.Min(c => Flat(p - c))).First());
        return chosen;
    }

    public static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }

    // ------------------------------------------------------------ player & camera
    public static GameObject AddPlayer(Vector3 pos, float yaw, out Camera cam)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player.prefab");
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.SetPositionAndRotation(pos + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 600f;
        cam.fieldOfView = 55f;
        camGo.AddComponent<AudioListener>();
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var tpc = camGo.AddComponent<ThirdPersonCamera>();
        tpc.target = player.transform;
        tpc.targetOffset = new Vector3(0, 1.45f, 0);
        tpc.distance = 4.2f; tpc.smallDistance = 1.4f; tpc.bigDistance = 9f;
        tpc.collisionMask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        camGo.transform.position = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 2.2f, -4f);
        camGo.transform.LookAt(pos + Vector3.up * 1.4f);
        var pc = player.GetComponent<PlayerController>();
        if (pc) pc.cameraTransform = camGo.transform;
        return player;
    }

    /// <summary>A global volume for a consistent cinematic look (bloom, tonemapping, gentle vignette).</summary>
    public static void AddLookVolume(string name, float bloom = 0.6f, float exposure = 0f, Color? tint = null, float vignette = 0.25f)
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/_Game", "Generated");
        string path = $"{GenDir}/{name}_Look.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var bl = profile.Add<Bloom>(true); bl.intensity.Override(bloom); bl.threshold.Override(0.95f); bl.scatter.Override(0.7f);
        var vg = profile.Add<Vignette>(true); vg.intensity.Override(vignette); vg.smoothness.Override(0.45f);
        var ca = profile.Add<ColorAdjustments>(true); ca.postExposure.Override(exposure); ca.contrast.Override(8f); ca.saturation.Override(6f);
        if (tint.HasValue) ca.colorFilter.Override(tint.Value);
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        AssetDatabase.SaveAssets();
        var go = new GameObject(name + " Look Volume");
        var v = go.AddComponent<Volume>();
        v.isGlobal = true; v.priority = 5; v.sharedProfile = profile;
    }

    // ------------------------------------------------------------ objects
    public static Transform Group(string name, Transform parent = null)
    {
        var g = new GameObject(name).transform;
        if (parent) g.SetParent(parent, false);
        return g;
    }

    public static Transform Shot(string name, Transform parent, Vector3 pos, Vector3 lookAt)
    {
        // Keep cutscene cameras out of walls: if geometry sits between the subject and the camera,
        // pull the camera in to just in front of it.
        Physics.SyncTransforms();
        var dir = pos - lookAt;
        float dist = dir.magnitude;
        if (dist > 0.01f && Physics.SphereCast(lookAt, 0.2f, dir / dist, out var hit, dist, ~0, QueryTriggerInteraction.Ignore))
            pos = lookAt + dir / dist * Mathf.Max(0.8f, hit.distance - 0.15f);
        var t = Group(name, parent);
        t.position = pos;
        t.rotation = Quaternion.LookRotation(lookAt - pos);
        return t;
    }

    public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider = true, Vector3? euler = null)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        else if (type == PrimitiveType.Cylinder)
        {
            // A cylinder's built-in CapsuleCollider can't be flatter than a sphere, so a flat pad would
            // get an invisible ball on top. Use a convex mesh collider that matches the visible shape.
            Object.DestroyImmediate(g.GetComponent<Collider>());
            var mc = g.AddComponent<MeshCollider>();
            mc.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh;
            mc.convex = true;
        }
        if (parent) g.transform.SetParent(parent, true);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.transform.rotation = Quaternion.Euler(euler ?? Vector3.zero);
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    public static Material Mat(string name, Color c, float smooth = 0.4f, float metal = 0f, Color? emission = null)
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/_Game", "Generated");
        string path = $"{GenDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Light PointLight(Transform parent, Vector3 pos, Color c, float intensity, float range)
    {
        var g = new GameObject("Light");
        g.transform.SetParent(parent, true);
        g.transform.position = pos;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        return l;
    }

    public static GameObject Spawn(string assetPath, Transform parent, Vector3 pos, float yaw = 0f, float scale = 1f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (!prefab) { Debug.LogWarning("Missing prefab " + assetPath); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (parent) g.transform.SetParent(parent, true);
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        g.transform.localScale *= scale;
        return g;
    }

    public static string Find(string nameFilter, string folder = "Assets", string type = "")
    {
        var guids = AssetDatabase.FindAssets(nameFilter + (string.IsNullOrEmpty(type) ? "" : " t:" + type), new[] { folder });
        return guids.Length > 0 ? AssetDatabase.GUIDToAssetPath(guids[0]) : null;
    }

    public static T Load<T>(string nameFilter, string folder = "Assets") where T : Object
    {
        foreach (var g in AssetDatabase.FindAssets(nameFilter + " t:" + typeof(T).Name, new[] { folder }))
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g));
            if (a) return a;
        }
        return null;
    }

    public static AudioClip Clip(string name) => Load<AudioClip>(name);

    public static StorySequence Story(string name, Transform parent, params StorySequence.Beat[] beats)
    {
        var g = Group(name, parent).gameObject;
        var s = g.AddComponent<StorySequence>();
        s.beats = beats;
        return s;
    }

    public static StorySequence.Beat Beat(string speaker, string text, float seconds, Transform shot = null, Transform lookAt = null, float push = 0.6f)
        => new StorySequence.Beat { speaker = speaker, text = text, seconds = seconds, shot = shot, lookAt = lookAt, pushIn = push };

    public static void SetBuildScenes()
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (var n in Game.Flow)
        {
            var p = $"{SceneDir}/{n}.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(p)) list.Add(new EditorBuildSettingsScene(p, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }
}
