using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports Asset Store packages that were downloaded through Package Manager > My Assets
/// (they land in %APPDATA%/Unity/Asset Store-5.x), then upgrades their built-in-pipeline
/// materials to URP Lit so nothing renders pink.
/// Menu: Tools > Shrink & Grow > Import Store Packages / Convert Materials To URP.
/// </summary>
public static class AssetStoreImport
{
    /// <summary>Filename fragments of the packages the game uses (case-insensitive).</summary>
    public static readonly string[] Wanted =
    {
        "Battle Royale Duo", "High Poly Drone", "Simple Face Makeup", "Apartment Kit",
        "Free Modular Kit", "Sci-Fi Styled Modular", "Modular SciFi Pack", "Sci-Fi Office",
        "Stylize Modular House", "Courtyard", "Genies", "Simple Gems",
        "Cliff", "Point Grass", "Riverside", "Sappho", "Keypad", "Surveillance", "CRT", "Keyboard",
        "Phone", "Easy Door", "Medieval", "Epic Fantasy", "UI Sound", "Background Music", "Cinematic Music",
        "Cyberpunk", "Heavenly", "Ghost Effect", "Magic Effects", "Low Poly Wind", "Fire VFX",
    };

    /// <summary>Asset Store product IDs (the number at the end of each store URL), see Docs/AssetChecklist.md.</summary>
    public static readonly long[] ProductIds =
    {
        124055, 185080, 231255, 159956, 85732, 82913, 354154, 195067, 220218, 49377, 73764, 336166,
        260986, 262151, 327620, 264577, 157334, 401512, 181455, 309567,
        310781, 382266, 425992, 425998, 432944, 376758, 419780,
        247933, 182586, 266226, 282923, 207854, 389712,
    };

    /// <summary>
    /// Asks the Editor's own Package Manager download service to fetch every product above
    /// (only works for assets in the signed-in account's My Assets). Uses internal API via reflection.
    /// </summary>
    [MenuItem("Tools/Shrink & Grow/Download Store Packages")]
    public static string DownloadAll()
    {
        const string ns = "UnityEditor.PackageManager.UI.Internal.";
        var asm = typeof(Editor).Assembly;
        var containerType = asm.GetType(ns + "ServicesContainer");
        var managerType = asm.GetType(ns + "AssetStoreDownloadManager");
        if (containerType == null || managerType == null) return "Package Manager internals not found in this Unity version.";
        var instProp = containerType.BaseType?.GetProperty("instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var container = instProp?.GetValue(null);
        if (container == null) return "ServicesContainer instance not available.";
        object manager = null;
        foreach (var t in new[] { managerType, asm.GetType(ns + "IAssetStoreDownloadManager") })
        {
            try { manager = containerType.GetMethod("Resolve").MakeGenericMethod(t).Invoke(container, null); } catch { }
            if (manager != null) break;
        }
        if (manager == null) return "Download manager not registered.";
        // Only the public batch overload is usable; skip products whose .unitypackage is already cached.
        var cached = Directory.Exists(CacheRoot) ? Directory.GetFiles(CacheRoot, "*.unitypackage", SearchOption.AllDirectories) : new string[0];
        var todo = ids ?? ProductIds;
        var download = managerType.GetMethod("Download", new[] { typeof(IEnumerable<long>) });
        var accepted = download.Invoke(manager, new object[] { (IEnumerable<long>)todo });
        return $"Requested {todo.Length} downloads (accepted={accepted}). {cached.Length} packages already cached. Re-check with DownloadState().";
    }

    static long[] ids;

    /// <summary>Downloads only the given product IDs.</summary>
    public static string Download(params long[] productIds) { ids = productIds; try { return DownloadAll(); } finally { ids = null; } }

    /// <summary>State of each download operation the Package Manager is tracking.</summary>
    public static string DownloadState()
    {
        const string ns = "UnityEditor.PackageManager.UI.Internal.";
        var asm = typeof(Editor).Assembly;
        var ct = asm.GetType(ns + "ServicesContainer");
        var mt = asm.GetType(ns + "AssetStoreDownloadManager");
        var c = ct.BaseType.GetProperty("instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
        var m = ct.GetMethod("Resolve").MakeGenericMethod(mt).Invoke(c, null);
        var getOp = mt.GetMethod("GetDownloadOperation");
        var lines = new List<string>();
        foreach (var id in ProductIds)
        {
            var op = getOp.Invoke(m, new object[] { (long?)id });
            if (op == null) continue;
            var t = op.GetType();
            lines.Add($"{id}: {t.GetProperty("state")?.GetValue(op)} {(float)(t.GetProperty("progressPercentage")?.GetValue(op) ?? 0f):P0} {t.GetProperty("errorMessage")?.GetValue(op)}");
        }
        return lines.Count == 0 ? "No downloads in progress." : string.Join("\n", lines);
    }

    static string CacheRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Unity", "Asset Store-5.x");

    /// <summary>Lists every wanted package and whether it has been downloaded yet.</summary>
    public static string Status()
    {
        var all = Directory.Exists(CacheRoot) ? Directory.GetFiles(CacheRoot, "*.unitypackage", SearchOption.AllDirectories) : new string[0];
        var lines = new List<string>();
        foreach (var w in Wanted)
        {
            var hit = all.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
            lines.Add((hit != null ? "READY    " : "MISSING  ") + w + (hit != null ? "  -> " + Path.GetFileName(hit) : ""));
        }
        return string.Join("\n", lines);
    }

    [MenuItem("Tools/Shrink & Grow/Import Store Packages")]
    public static string ImportAll()
    {
        var all = Directory.Exists(CacheRoot) ? Directory.GetFiles(CacheRoot, "*.unitypackage", SearchOption.AllDirectories) : new string[0];
        var done = new List<string>();
        foreach (var w in Wanted)
        {
            var hit = all.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
            if (hit == null) continue;
            AssetDatabase.ImportPackage(hit, false);
            done.Add(Path.GetFileName(hit));
        }
        return done.Count == 0 ? "Nothing downloaded yet.\n" + Status() : "Queued import: " + string.Join(", ", done);
    }

    [MenuItem("Tools/Shrink & Grow/Convert Materials To URP")]
    public static string ConvertAllMenu() => ConvertFolder("Assets");

    /// <summary>Upgrades Standard / Legacy / Mobile materials under a folder to URP Lit, keeping textures and colours.</summary>
    public static string ConvertFolder(string folder)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        int converted = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith("Assets/")) continue;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == null) continue;
            string s = m.shader.name;
            bool builtIn = s == "Standard" || s == "Standard (Specular setup)" || s.StartsWith("Legacy Shaders/")
                           || s.StartsWith("Mobile/") || s == "Autodesk Interactive" || s == "Hidden/InternalErrorShader"
                           || s.StartsWith("Nature/");
            if (!builtIn) continue;

            var mainTex = Tex(m, "_MainTex");
            var color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            var bump = Tex(m, "_BumpMap");
            float bumpScale = m.HasProperty("_BumpScale") ? m.GetFloat("_BumpScale") : 1f;
            var metalMap = Tex(m, "_MetallicGlossMap");
            float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float smooth = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : m.HasProperty("_Shininess") ? m.GetFloat("_Shininess") : 0.3f;
            var occ = Tex(m, "_OcclusionMap");
            var emisMap = Tex(m, "_EmissionMap");
            var emis = m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION") ? m.GetColor("_EmissionColor") : Color.black;
            float mode = m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 0f; // 0 opaque, 1 cutout, 2 fade, 3 transparent
            bool cutout = mode == 1f || s.Contains("Cutout");
            bool transparent = mode >= 2f || s.Contains("Transparent");
            var tiling = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one;
            var offset = m.HasProperty("_MainTex") ? m.GetTextureOffset("_MainTex") : Vector2.zero;

            m.shader = lit;
            m.SetTexture("_BaseMap", mainTex);
            m.SetColor("_BaseColor", color);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetTextureOffset("_BaseMap", offset);
            if (bump) { m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", bumpScale); m.EnableKeyword("_NORMALMAP"); }
            if (metalMap) { m.SetTexture("_MetallicGlossMap", metalMap); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", smooth);
            if (occ) { m.SetTexture("_OcclusionMap", occ); m.EnableKeyword("_OCCLUSIONMAP"); }
            if (emisMap || emis.maxColorComponent > 0.01f)
            {
                m.SetTexture("_EmissionMap", emisMap);
                m.SetColor("_EmissionColor", emis);
                m.EnableKeyword("_EMISSION");
            }
            if (cutout) { m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : 0.5f); }
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            converted++;
        }
        AssetDatabase.SaveAssets();
        return $"Converted {converted} materials under {folder}";
    }

    static Texture Tex(Material m, string prop) => m.HasProperty(prop) ? m.GetTexture(prop) : null;
}
