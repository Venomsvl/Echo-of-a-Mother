using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Replaces sharp cube primitives in the open scene with rounded-box meshes built at the
/// object's real size, so the bevels stay even on long or flat shapes.
/// Fabric-looking objects (mattresses, cushions, tent...) get bigger, puffier rounding.
/// Menu: Tools > Shrink & Grow > Soften Edges In Scene.
/// </summary>
public static class SoftenEdges
{
    static readonly string[] FabricWords = { "Lavender", "Periwinkle", "Pink", "Violet", "Quilt", "Mattress", "Cushion", "Tent", "Curtain", "Rose", "Orange" };

    [MenuItem("Tools/Shrink & Grow/Soften Edges In Scene")]
    static void MenuSoften()
    {
        var scene = EditorSceneManager.GetActiveScene();
        int n = SoftenScene($"Assets/_Game/Meshes/{scene.name}_Rounded.asset");
        Debug.Log($"Softened {n} objects in {scene.name}");
    }

    /// <summary>Rounds every Cube primitive in the active scene. Returns how many were changed.</summary>
    public static int SoftenScene(string meshAssetPath)
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Game/Meshes")) AssetDatabase.CreateFolder("Assets/_Game", "Meshes");
        AssetDatabase.DeleteAsset(meshAssetPath);

        var cache = new Dictionary<string, Mesh>();
        Mesh container = null;
        int count = 0;
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            bool isCube = mf.sharedMesh.name == "Cube";
            if (!isCube || mf.name.StartsWith("Sky")) continue;

            var t = mf.transform;
            Vector3 size = t.localScale;
            var mat = mf.GetComponent<Renderer>().sharedMaterial;
            bool fabric = mat != null && System.Array.Exists(FabricWords, w => mat.name.Contains(w));
            float minDim = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            float radius = fabric ? Mathf.Min(minDim * 0.42f, 1f) : Mathf.Min(minDim * 0.2f, 0.4f);
            float puff = fabric ? minDim * 0.12f : 0f;

            string key = $"{size.x:F2}_{size.y:F2}_{size.z:F2}_{radius:F2}_{puff:F2}";
            if (!cache.TryGetValue(key, out var mesh))
            {
                mesh = Build(size, radius, puff);
                mesh.name = "Rounded_" + key;
                if (container == null) { AssetDatabase.CreateAsset(mesh, meshAssetPath); container = mesh; }
                else AssetDatabase.AddObjectToAsset(mesh, container);
                cache[key] = mesh;
            }

            mf.sharedMesh = mesh;
            t.localScale = Vector3.one;
            var box = mf.GetComponent<BoxCollider>();
            if (box != null) { box.center = Vector3.zero; box.size = size; }
            count++;
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        return count;
    }

    /// <summary>A box of the given size with rounded edges (radius) and slightly bulging faces (puff).</summary>
    public static Mesh Build(Vector3 size, float radius, float puff)
    {
        Vector3 h = size * 0.5f;
        radius = Mathf.Min(radius, h.x, Mathf.Min(h.y, h.z));
        Vector3 inner = h - Vector3.one * radius;
        var axes = new[] { Samples(h.x, radius), Samples(h.y, radius), Samples(h.z, radius) };

        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        for (int a = 0; a < 3; a++)
        for (int s = -1; s <= 1; s += 2)
        {
            int u = (a + 1) % 3, v = (a + 2) % 3;
            float[] us = axes[u], vs = axes[v];
            int start = verts.Count;
            for (int i = 0; i < us.Length; i++)
            for (int j = 0; j < vs.Length; j++)
            {
                Vector3 p = Vector3.zero;
                p[a] = s * h[a]; p[u] = us[i]; p[v] = vs[j];
                Vector3 c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                Vector3 n = (p - c).normalized;
                Vector3 pos = c + n * radius;
                float wu = 1f - Mathf.Pow(us[i] / h[u], 2f), wv = 1f - Mathf.Pow(vs[j] / h[v], 2f);
                pos[a] += s * puff * Mathf.Max(0f, wu * wv);
                verts.Add(pos);
                normals.Add(n);
                uvs.Add(new Vector2((float)i / (us.Length - 1), (float)j / (vs.Length - 1)));
            }
            for (int i = 0; i < us.Length - 1; i++)
            for (int j = 0; j < vs.Length - 1; j++)
            {
                int i0 = start + i * vs.Length + j, i1 = i0 + 1, i2 = i0 + vs.Length, i3 = i2 + 1;
                AddTri(tris, verts, normals, i0, i1, i2);
                AddTri(tris, verts, normals, i1, i3, i2);
            }
        }

        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    // Grid positions along one axis: dense inside the rounded zones at both ends, a few in the middle.
    static float[] Samples(float half, float radius)
    {
        const int edgeSteps = 5, midSteps = 4;
        var list = new List<float>();
        float innerHalf = half - radius;
        for (int k = 0; k < edgeSteps; k++) list.Add(-half + radius * (1f - Mathf.Cos(k / (float)edgeSteps * Mathf.PI * 0.5f)));
        for (int k = 0; k <= midSteps; k++) list.Add(Mathf.Lerp(-innerHalf, innerHalf, k / (float)midSteps));
        for (int k = edgeSteps - 1; k >= 0; k--) list.Add(half - radius * (1f - Mathf.Cos(k / (float)edgeSteps * Mathf.PI * 0.5f)));
        return list.ToArray();
    }

    static void AddTri(List<int> tris, List<Vector3> v, List<Vector3> n, int a, int b, int c)
    {
        Vector3 face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        if (Vector3.Dot(face, n[a] + n[b] + n[c]) < 0f) { int tmp = b; b = c; c = tmp; }
        tris.Add(a); tris.Add(b); tris.Add(c);
    }
}
