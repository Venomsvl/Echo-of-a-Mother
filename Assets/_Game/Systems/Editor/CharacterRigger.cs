using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Turns the new character models into game-ready, customizable characters.
///
/// Clara (Woman_01.fbx) arrives as a 590k-vertex static sculpt with no skeleton. We:
///   1. simplify it (vertex clustering) to a game-friendly mesh,
///   2. line it up with the old Mixamo Clara rig (Ch22, same T-pose) and copy that rig's skin
///      weights onto every vertex (nearest neighbours, never across left/right limbs),
///   3. split it into material parts (skin, hair, jacket, top, pants, shoes) by bone and position,
///      so ClaraLook can recolour each part from the character creator.
/// Adam (the Mixamo-rigged boy) only needs step 3.
/// </summary>
public static class CharacterRigger
{
    public const string OutDir = "Assets/_Game/Characters/Rigged";
    public const string ClaraPrefab = OutDir + "/Clara_Rigged.prefab";
    public const string AdamPrefab = OutDir + "/Adam_Rigged.prefab";
    const string ClaraSculpt = "Assets/_Game/Characters/Source/Clara/Clara_Woman01.fbx";
    const string ClaraTemplate = "Assets/_Game/Characters/Clara/Clara_Ch22.fbx";
    const string AdamRigged = "Assets/_Game/Characters/Source/Adam/Anims/Adam_T-Pose-rigged.fbx";

    enum Part { Skin, Hair, Jacket, Top, Pants, Shoes }
    static readonly string[] PartNames = { "Skin", "Hair", "Jacket", "Top", "Pants", "Shoes" };

    [MenuItem("Tools/Shrink & Grow/Rig New Characters")]
    public static string RigAll()
    {
        // Start clean: mesh assets can't be overwritten in place (CopySerialized drops mesh data).
        foreach (var a in new[] { "Clara_Body.asset", "Adam_Body.asset", "Clara_Rigged.prefab", "Adam_Rigged.prefab", "_test.asset" })
            AssetDatabase.DeleteAsset(OutDir + "/" + a);
        AssetDatabase.Refresh();
        return RigClara() + "\n" + RigAdam();
    }

    // ------------------------------------------------------------------ Clara
    public static string RigClara()
    {
        EnsureFolder(OutDir);
        SetHumanoid(ClaraTemplate);
        var tmpl = Instantiate(ClaraTemplate);
        tmpl.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        // Source samples: every template skin vertex in bind pose, with its weights on a unified bone list.
        var bones = new List<Transform>();
        var boneIdx = new Dictionary<Transform, int>();
        var srcPos = new List<Vector3>();
        var srcW = new List<BoneWeight>();
        foreach (var smr in tmpl.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.sharedMesh) continue;
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var m = smr.transform.localToWorldMatrix; // the baked mesh comes out without the renderer's scale
            var v = baked.vertices;
            var w = smr.sharedMesh.boneWeights;
            if (w.Length != v.Length) continue;
            int Map(int i)
            {
                var b = smr.bones[i];
                if (!boneIdx.TryGetValue(b, out int g)) { g = bones.Count; bones.Add(b); boneIdx[b] = g; }
                return g;
            }
            for (int i = 0; i < v.Length; i++)
            {
                srcPos.Add(m.MultiplyPoint3x4(v[i]));
                var bw = w[i];
                srcW.Add(new BoneWeight
                {
                    boneIndex0 = Map(bw.boneIndex0), weight0 = bw.weight0,
                    boneIndex1 = Map(bw.boneIndex1), weight1 = bw.weight1,
                    boneIndex2 = Map(bw.boneIndex2), weight2 = bw.weight2,
                    boneIndex3 = Map(bw.boneIndex3), weight3 = bw.weight3,
                });
            }
            Object.DestroyImmediate(baked);
        }
        var tb = BoundsOf(srcPos);
        float H = tb.size.y;

        // Target: the sculpt, simplified, in world space.
        var sculpt = Instantiate(ClaraSculpt);
        var mf = sculpt.GetComponentInChildren<MeshFilter>();
        var raw = mf.sharedMesh;
        var rawV = raw.vertices;
        var toWorld = mf.transform.localToWorldMatrix;
        for (int i = 0; i < rawV.Length; i++) rawV[i] = toWorld.MultiplyPoint3x4(rawV[i]);
        var rawT = raw.triangles;
        Object.DestroyImmediate(sculpt);

        var sb = BoundsOf(rawV);
        Simplify(rawV, rawT, sb.size.y / 230f, out var tv, out var tt);

        // Line the sculpt up with the template: same height, feet on the same floor, centred,
        // and turned whichever way fits the template best.
        var grid = new Grid(srcPos, H / 40f);
        float s = H / sb.size.y;
        Vector3 Align(Vector3 p, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0) * new Vector3(p.x - sb.center.x, p.y - sb.min.y, p.z - sb.center.z) * s;
            return new Vector3(q.x + tb.center.x, q.y + tb.min.y, q.z + tb.center.z);
        }
        float bestYaw = 0, bestErr = float.MaxValue;
        foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
        {
            double err = 0; int n = 0;
            for (int i = 0; i < tv.Count; i += Mathf.Max(1, tv.Count / 3000))
            {
                var p = Align(tv[i], yaw);
                err += Vector3.Distance(p, srcPos[grid.Nearest(p)]); n++;
            }
            if (err / n < bestErr) { bestErr = (float)(err / n); bestYaw = yaw; }
        }
        for (int i = 0; i < tv.Count; i++) tv[i] = Align(tv[i], bestYaw);

        // Copy weights: k nearest template vertices, inverse-distance blended, never across sides.
        var boneSide = bones.Select(b => Mathf.Abs(b.position.x - tb.center.x) > H * 0.03f ? Mathf.Sign(b.position.x - tb.center.x) : 0f).ToArray();
        var weights = new BoneWeight[tv.Count];
        var acc = new Dictionary<int, float>();
        for (int i = 0; i < tv.Count; i++)
        {
            var p = tv[i];
            float side = Mathf.Abs(p.x - tb.center.x) > H * 0.02f ? Mathf.Sign(p.x - tb.center.x) : 0f;
            acc.Clear();
            foreach (var (j, d) in grid.KNearest(p, 8))
            {
                float f = 1f / (d * d + 1e-6f);
                var w = srcW[j];
                void Add(int b, float bw)
                {
                    if (bw <= 0f) return;
                    if (side != 0f && boneSide[b] != 0f && boneSide[b] != side) return;
                    acc[b] = (acc.TryGetValue(b, out var o) ? o : 0f) + bw * f;
                }
                Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
            }
            if (acc.Count == 0) { var w0 = srcW[grid.Nearest(p)]; acc[w0.boneIndex0] = 1f; }
            var top = acc.OrderByDescending(kv => kv.Value).Take(4).ToArray();
            float sum = top.Sum(kv => kv.Value);
            var r = new BoneWeight();
            if (top.Length > 0) { r.boneIndex0 = top[0].Key; r.weight0 = top[0].Value / sum; }
            if (top.Length > 1) { r.boneIndex1 = top[1].Key; r.weight1 = top[1].Value / sum; }
            if (top.Length > 2) { r.boneIndex2 = top[2].Key; r.weight2 = top[2].Value / sum; }
            if (top.Length > 3) { r.boneIndex3 = top[3].Key; r.weight3 = top[3].Value / sum; }
            weights[i] = r;
        }

        // Refit the arm joints to Woman_01: her jacket makes her torso wider than the template's, so
        // the template shoulders sit inside her body and her arms would swing into it. Move each
        // upper arm out by the torso-width difference, and stretch the forearm/hand to her arm span.
        string refit = RefitArms(bones, srcPos, tv, tb.center.x, H);

        // Remove the template's own meshes, keep its skeleton + humanoid Animator.
        foreach (var smr in tmpl.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr.gameObject.transform.childCount == 0 ? (Object)smr.gameObject : smr);
        var body = new GameObject("Clara_Body");
        body.transform.SetParent(tmpl.transform, false);
        var parts = Classify(tv, tt, weights, bones, tb.center.x, H, false);
        var mesh = BuildMesh("Clara_Body", tv, tt, weights, parts, body.transform, bones);
        var nsmr = body.AddComponent<SkinnedMeshRenderer>();
        nsmr.sharedMesh = SaveMesh(mesh, OutDir + "/Clara_Body.asset");
        nsmr.bones = bones.ToArray();
        nsmr.rootBone = bones.FirstOrDefault(b => b.name.ToLower().Contains("hips")) ?? bones[0];
        nsmr.sharedMaterials = Materials("Clara", new[]
        {
            new Color(0.93f, 0.76f, 0.62f), new Color(0.3f, 0.18f, 0.1f), new Color(0.27f, 0.42f, 0.75f),
            new Color(0.92f, 0.9f, 0.86f), new Color(0.32f, 0.36f, 0.3f), new Color(0.95f, 0.95f, 0.95f),
        });
        nsmr.updateWhenOffscreen = true;
        tmpl.name = "Clara_Rigged";
        PrefabUtility.SaveAsPrefabAsset(tmpl, ClaraPrefab);
        Object.DestroyImmediate(tmpl);
        var counts = string.Join(" ", Enumerable.Range(0, 6).Select(k => PartNames[k] + ":" + parts.Count(x => x == k)));
        return $"Clara ({refit}): {rawV.Length} -> {tv.Count} verts, {tt.Count / 3} tris, yaw {bestYaw}, fit err {bestErr / H:P1} of height, parts {counts}";
    }

    static string RefitArms(List<Transform> bones, List<Vector3> src, List<Vector3> dst, float cx, float H)
    {
        Transform Bone(string end) => bones.FirstOrDefault(b => b && b.name.EndsWith(end));
        var lArm = Bone("LeftArm"); var rArm = Bone("RightArm");
        if (!lArm || !rArm) return "no arms";
        float shoulderY = (lArm.position.y + rArm.position.y) * 0.5f;
        float HalfWidth(List<Vector3> pts, float y, float band) =>
            pts.Where(p => Mathf.Abs(p.y - y) < band).Select(p => Mathf.Abs(p.x - cx)).DefaultIfEmpty(0f).Max();
        float sliceY = shoulderY - H * 0.12f;
        float tTorso = HalfWidth(src, sliceY, H * 0.025f), wTorso = HalfWidth(dst, sliceY, H * 0.025f);
        float tSpan = src.Max(p => Mathf.Abs(p.x - cx)), wSpan = dst.Max(p => Mathf.Abs(p.x - cx));
        float delta = Mathf.Clamp(wTorso - tTorso, 0f, H * 0.08f) + H * 0.008f;
        float extra = Mathf.Clamp(wSpan - tSpan - delta, -H * 0.05f, H * 0.08f);
        foreach (var (side, arm, fore, hand) in new[] { ("Left", lArm, Bone("LeftForeArm"), Bone("LeftHand")), ("Right", rArm, Bone("RightForeArm"), Bone("RightHand")) })
        {
            float s = Mathf.Sign(arm.position.x - cx);
            arm.position += Vector3.right * s * delta;
            if (fore) fore.position += Vector3.right * s * extra * 0.5f;
            if (hand) hand.position += Vector3.right * s * extra * 0.5f;
        }
        return $"arms out {delta / H:P1}, span {extra / H:P1}";
    }

    // ------------------------------------------------------------------ Adam
    public static string RigAdam()
    {
        EnsureFolder(OutDir);
        SetHumanoid(AdamRigged);
        var g = Instantiate(AdamRigged);
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var smr = g.GetComponentInChildren<SkinnedMeshRenderer>();
        var src = smr.sharedMesh;
        var baked = new Mesh(); smr.BakeMesh(baked, true);
        var m = smr.transform.localToWorldMatrix; // the baked mesh comes out without the renderer's scale
        var wv = baked.vertices.Select(v => m.MultiplyPoint3x4(v)).ToList();
        var b = BoundsOf(wv);
        var tris = src.triangles.ToList();
        var parts = Classify(wv, tris, src.boneWeights, smr.bones.ToList(), b.center.x, b.size.y, true);

        var mesh = Object.Instantiate(src);
        mesh.name = "Adam_Body";
        SetParts(mesh, tris, parts);
        smr.sharedMesh = SaveMesh(mesh, OutDir + "/Adam_Body.asset");
        smr.sharedMaterials = Materials("Adam", new[]
        {
            new Color(0.96f, 0.8f, 0.66f), new Color(0.35f, 0.2f, 0.1f), new Color(0.22f, 0.45f, 0.78f),
            new Color(0.95f, 0.93f, 0.88f), new Color(0.25f, 0.28f, 0.4f), new Color(0.9f, 0.35f, 0.25f),
        });
        g.name = "Adam_Rigged";
        PrefabUtility.SaveAsPrefabAsset(g, AdamPrefab);
        Object.DestroyImmediate(g);
        Object.DestroyImmediate(baked);
        return $"Adam: {src.vertexCount} verts, parts " + string.Join(" ", Enumerable.Range(0, 6).Select(k => PartNames[k] + ":" + parts.Count(x => x == k)));
    }

    // ------------------------------------------------------------------ Adam (the RigModels little boy)
    public const string BoyPrefab = OutDir + "/LittleBoy_Rigged.prefab";
    const string BoyObj = "Assets/_Game/Characters/Source/LittleBoy/LittleBoy.obj";

    /// <summary>
    /// The little boy arrives as a static OBJ (no skeleton) with his own textures. He's used exactly
    /// as supplied: every vertex, UV and material part is kept. He's lined up with the Mixamo boy
    /// (same proportions, T-pose) and given that rig's skin weights, so he can play the humanoid
    /// animations.
    /// </summary>
    [MenuItem("Tools/Shrink & Grow/Rig Little Boy (Adam)")]
    public static string RigLittleBoy()
    {
        EnsureFolder(OutDir);
        SetHumanoid(AdamRigged);
        foreach (var a in new[] { "LittleBoy_Body.asset", "LittleBoy_Rigged.prefab" }) AssetDatabase.DeleteAsset(OutDir + "/" + a);
        var tmpl = Instantiate(AdamRigged);
        tmpl.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        // Template samples (bind pose) with weights on one bone list.
        var bones = new List<Transform>(); var boneIdx = new Dictionary<Transform, int>();
        var srcPos = new List<Vector3>(); var srcW = new List<BoneWeight>();
        foreach (var smr in tmpl.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var baked = new Mesh(); smr.BakeMesh(baked, true);
            var m = smr.transform.localToWorldMatrix;
            var v = baked.vertices; var w = smr.sharedMesh.boneWeights;
            if (w.Length != v.Length) continue;
            int Map(int i) { var b = smr.bones[i]; if (!boneIdx.TryGetValue(b, out int g)) { g = bones.Count; bones.Add(b); boneIdx[b] = g; } return g; }
            for (int i = 0; i < v.Length; i++)
            {
                srcPos.Add(m.MultiplyPoint3x4(v[i]));
                var bw = w[i];
                srcW.Add(new BoneWeight { boneIndex0 = Map(bw.boneIndex0), weight0 = bw.weight0, boneIndex1 = Map(bw.boneIndex1), weight1 = bw.weight1, boneIndex2 = Map(bw.boneIndex2), weight2 = bw.weight2, boneIndex3 = Map(bw.boneIndex3), weight3 = bw.weight3 });
            }
            Object.DestroyImmediate(baked);
        }
        var tb = BoundsOf(srcPos); float H = tb.size.y;

        // The boy: all parts, kept as separate submeshes with their own UVs and materials.
        var boy = Instantiate(BoyObj);
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var subs = new List<List<int>>(); var srcMats = new List<Material>();
        foreach (var mf in boy.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>();
            int baseV = verts.Count; var m = mf.transform.localToWorldMatrix;
            verts.AddRange(mesh.vertices.Select(p => m.MultiplyPoint3x4(p)));
            var uv = mesh.uv; uvs.AddRange(uv.Length == mesh.vertexCount ? uv : new Vector2[mesh.vertexCount]);
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                subs.Add(mesh.GetTriangles(s).Select(i => i + baseV).ToList());
                srcMats.Add(mr && s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null);
            }
        }
        Object.DestroyImmediate(boy);

        var sb = BoundsOf(verts);
        var grid = new Grid(srcPos, H / 40f);
        float scl = H / sb.size.y;
        Vector3 Align(Vector3 p, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0) * new Vector3(p.x - sb.center.x, p.y - sb.min.y, p.z - sb.center.z) * scl;
            return new Vector3(q.x + tb.center.x, q.y + tb.min.y, q.z + tb.center.z);
        }
        float bestYaw = 0, bestErr = float.MaxValue;
        foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
        {
            double err = 0; int n = 0;
            for (int i = 0; i < verts.Count; i += Mathf.Max(1, verts.Count / 3000)) { var p = Align(verts[i], yaw); err += Vector3.Distance(p, srcPos[grid.Nearest(p)]); n++; }
            if (err / n < bestErr) { bestErr = (float)(err / n); bestYaw = yaw; }
        }
        for (int i = 0; i < verts.Count; i++) verts[i] = Align(verts[i], bestYaw);

        // Weights: 8 nearest template vertices, inverse-distance blended, never across left/right.
        var boneSide = bones.Select(b => Mathf.Abs(b.position.x - tb.center.x) > H * 0.03f ? Mathf.Sign(b.position.x - tb.center.x) : 0f).ToArray();
        // His hands are a different size from the template's, so finger weights land on the wrong
        // fingers and the idle pose's finger curl twists them. Fingers move rigidly with the hand.
        bool IsFinger(Transform b) { var n = b.name.ToLowerInvariant(); return n.Contains("thumb") || n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky"); }
        var remap = new int[bones.Count];
        for (int bi = 0; bi < bones.Count; bi++)
        {
            remap[bi] = bi;
            if (!IsFinger(bones[bi])) continue;
            for (var up = bones[bi].parent; up; up = up.parent)
                if (up.name.ToLowerInvariant().Contains("hand") && !IsFinger(up))
                {
                    if (!boneIdx.TryGetValue(up, out int hi)) { hi = bones.Count; bones.Add(up); boneIdx[up] = hi; }
                    remap[bi] = hi; break;
                }
        }
        if (boneSide.Length < bones.Count) boneSide = bones.Select(b => Mathf.Abs(b.position.x - tb.center.x) > H * 0.03f ? Mathf.Sign(b.position.x - tb.center.x) : 0f).ToArray();
        var weights = new BoneWeight[verts.Count];
        var acc = new Dictionary<int, float>();
        for (int i = 0; i < verts.Count; i++)
        {
            var p = verts[i];
            float side = Mathf.Abs(p.x - tb.center.x) > H * 0.02f ? Mathf.Sign(p.x - tb.center.x) : 0f;
            acc.Clear();
            foreach (var (j, d) in grid.KNearest(p, 8))
            {
                float f = 1f / (d * d + 1e-6f); var w = srcW[j];
                void Add(int b, float bw) { if (bw <= 0f) return; b = b < remap.Length ? remap[b] : b; if (side != 0f && boneSide[b] != 0f && boneSide[b] != side) return; acc[b] = (acc.TryGetValue(b, out var o) ? o : 0f) + bw * f; }
                Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
            }
            if (acc.Count == 0) { var w0 = srcW[grid.Nearest(p)]; acc[w0.boneIndex0] = 1f; }
            var top = acc.OrderByDescending(kv => kv.Value).Take(4).ToArray(); float sum = top.Sum(kv => kv.Value);
            var r = new BoneWeight();
            if (top.Length > 0) { r.boneIndex0 = top[0].Key; r.weight0 = top[0].Value / sum; }
            if (top.Length > 1) { r.boneIndex1 = top[1].Key; r.weight1 = top[1].Value / sum; }
            if (top.Length > 2) { r.boneIndex2 = top[2].Key; r.weight2 = top[2].Value / sum; }
            if (top.Length > 3) { r.boneIndex3 = top[3].Key; r.weight3 = top[3].Value / sum; }
            weights[i] = r;
        }

        foreach (var smr in tmpl.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr.gameObject.transform.childCount == 0 ? (Object)smr.gameObject : smr);
        var body = new GameObject("LittleBoy_Body");
        body.transform.SetParent(tmpl.transform, false);
        var outMesh = new Mesh { name = "LittleBoy_Body", indexFormat = IndexFormat.UInt32 };
        var toLocal = body.transform.worldToLocalMatrix;
        outMesh.SetVertices(verts.Select(p => toLocal.MultiplyPoint3x4(p)).ToList());
        outMesh.SetUVs(0, uvs);
        outMesh.boneWeights = weights;
        outMesh.bindposes = bones.Select(b => b.worldToLocalMatrix * body.transform.localToWorldMatrix).ToArray();
        outMesh.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) outMesh.SetTriangles(subs[s], s);
        outMesh.RecalculateNormals(); outMesh.RecalculateBounds();
        var nsmr = body.AddComponent<SkinnedMeshRenderer>();
        nsmr.sharedMesh = SaveMesh(outMesh, OutDir + "/LittleBoy_Body.asset");
        nsmr.bones = bones.ToArray();
        nsmr.rootBone = bones.FirstOrDefault(b => b.name.ToLower().Contains("hips")) ?? bones[0];
        nsmr.updateWhenOffscreen = true;

        // His own textures on URP materials (one per part, exactly as the OBJ's .mtl assigns them).
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var mats = new Material[subs.Count];
        for (int s = 0; s < subs.Count; s++)
        {
            var src = srcMats[s];
            string nm = src ? src.name : "Part" + s;
            string path = $"{OutDir}/LittleBoy_{nm}.mat";
            AssetDatabase.DeleteAsset(path);
            var m = new Material(lit) { name = "LittleBoy_" + nm };
            var tex = src ? src.mainTexture : null;
            if (!tex)
            {
                string key = nm.ToLower().Contains("cloth") ? "Cloth" : nm.ToLower().Contains("eye") ? "Eyes" : nm.ToLower().Contains("hair") ? "Hair" : nm.ToLower().Contains("mouth") ? "Mouth" : "Skin";
                var guid = AssetDatabase.FindAssets(key + " t:Texture2D", new[] { "Assets/_Game/Characters/Source/LittleBoy" }).FirstOrDefault();
                if (guid != null) tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
            }
            m.SetTexture("_BaseMap", tex); m.mainTexture = tex;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", nm.ToLower().Contains("eye") ? 0.8f : nm.ToLower().Contains("hair") ? 0.35f : 0.2f);
            AssetDatabase.CreateAsset(m, path);
            mats[s] = m;
        }
        nsmr.sharedMaterials = mats;
        tmpl.name = "LittleBoy_Rigged";
        PrefabUtility.SaveAsPrefabAsset(tmpl, BoyPrefab);
        Object.DestroyImmediate(tmpl);
        return $"LittleBoy: {verts.Count} verts, {subs.Count} parts ({string.Join(",", srcMats.Select(x => x ? x.name : "null"))}), yaw {bestYaw}, fit err {bestErr / H:P1} of height";
    }

    // ------------------------------------------------------------------ parts
    /// <summary>Material part per triangle, from the dominant bone of its vertices plus head/neck geometry.</summary>
    static int[] Classify(List<Vector3> v, List<int> t, BoneWeight[] w, List<Transform> bones, float centerX, float H, bool kid)
    {
        string Bn(int i) => bones[i] ? bones[i].name.ToLowerInvariant() : "";
        Transform Find(string key) => bones.FirstOrDefault(x => x && x.name.ToLowerInvariant().EndsWith(key));
        var head = Find("head"); var neck = Find("neck"); var hips = Find("hips"); var spine = Find("spine");
        var lFoot = Find("leftfoot"); var rFoot = Find("rightfoot");
        float ankleY = Mathf.Max(lFoot ? lFoot.position.y : 0f, rFoot ? rFoot.position.y : 0f) + H * 0.012f;
        // Character faces +Z (Mixamo convention) after alignment.
        var vp = new int[v.Count];
        for (int i = 0; i < v.Count; i++)
        {
            var bw = w[i];
            string n = Bn(bw.boneIndex0);
            var p = v[i];
            Part part;
            if (n.Contains("hand") || n.Contains("thumb") || n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky"))
                part = Part.Skin;
            else if (n.Contains("foot") || n.Contains("toe")) part = Part.Shoes;
            else if (kid && n.Contains("hips") && hips && p.y > hips.position.y - H * 0.015f)
                part = Mathf.Abs(p.x - centerX) < H * 0.045f && p.z > 0f ? Part.Top : Part.Jacket; // jacket hangs over the hips
            else if (n.Contains("leg") || n.Contains("hips")) part = p.y < ankleY ? Part.Shoes : Part.Pants;
            else if ((n.Contains("head") || n.Contains("eye")) && head)
            {
                var rel = p - head.position;
                float hs = kid ? H * 1.45f : H; // kids have big heads relative to their height
                // Face = the front of the head, below the hairline and inside the side strands.
                bool face = rel.z > hs * 0.025f && rel.y < hs * (kid ? 0.07f : 0.056f) && Mathf.Abs(rel.x) < hs * 0.038f;
                part = face ? Part.Skin : Part.Hair;
            }
            else if (n.Contains("neck") && neck)
            {
                var rel = p - neck.position;
                // Clara wears a turtleneck; Adam's jacket collar sits on his neck.
                part = new Vector2(rel.x, rel.z).magnitude > H * 0.042f ? (kid ? Part.Jacket : Part.Top) : Part.Skin;
            }
            else if (n.Contains("spine") || n.Contains("shoulder") || n.Contains("arm"))
            {
                // Adam's jacket is open at the front: the shirt shows through in the middle.
                bool torso = !n.Contains("arm") && !n.Contains("shoulder");
                if (kid) part = torso && Mathf.Abs(p.x - centerX) < H * 0.045f && p.z > 0f ? Part.Top : Part.Jacket;
                // Clara: her open cropped jacket shows the top down the middle and below the hem.
                else if (torso && (n.EndsWith("spine") || (Mathf.Abs(p.x - centerX) < H * 0.032f && p.z > (spine ? spine.position.z : 0f) + H * 0.03f))) part = Part.Top;
                else part = Part.Jacket;
            }
            else part = Part.Jacket;
            vp[i] = (int)part;
        }
        var tp = new int[t.Count / 3];
        for (int k = 0; k < tp.Length; k++)
        {
            int a = vp[t[k * 3]], b = vp[t[k * 3 + 1]], c = vp[t[k * 3 + 2]];
            tp[k] = a == b || a == c ? a : b == c ? b : a;
        }
        return tp;
    }

    static Mesh BuildMesh(string name, List<Vector3> worldV, List<int> t, BoneWeight[] w, int[] triPart, Transform space, List<Transform> bones)
    {
        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        var toLocal = space.worldToLocalMatrix;
        mesh.SetVertices(worldV.Select(p => toLocal.MultiplyPoint3x4(p)).ToList());
        mesh.boneWeights = w;
        mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * space.localToWorldMatrix).ToArray();
        SetParts(mesh, t, triPart);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void SetParts(Mesh mesh, List<int> t, int[] triPart)
    {
        mesh.subMeshCount = PartNames.Length;
        for (int k = 0; k < PartNames.Length; k++)
        {
            var idx = new List<int>();
            for (int i = 0; i < triPart.Length; i++)
                if (triPart[i] == k) { idx.Add(t[i * 3]); idx.Add(t[i * 3 + 1]); idx.Add(t[i * 3 + 2]); }
            mesh.SetTriangles(idx, k);
        }
    }

    static Material[] Materials(string who, Color[] colors)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var mats = new Material[PartNames.Length];
        for (int k = 0; k < mats.Length; k++)
        {
            string path = $"{OutDir}/{who}_{PartNames[k]}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", colors[k]);
            m.SetFloat("_Smoothness", k == (int)Part.Hair ? 0.45f : k == (int)Part.Shoes ? 0.35f : k == (int)Part.Skin ? 0.38f : 0.15f);
            EditorUtility.SetDirty(m);
            mats[k] = m;
        }
        return mats;
    }

    // ------------------------------------------------------------------ helpers
    /// <summary>Vertex clustering: merges every vertex inside a grid cell, drops collapsed triangles.</summary>
    static void Simplify(Vector3[] v, int[] t, float cell, out List<Vector3> outV, out List<int> outT)
    {
        var map = new Dictionary<Vector3Int, int>();
        var sum = new List<Vector3>(); var cnt = new List<int>();
        var remap = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var key = Vector3Int.FloorToInt(v[i] / cell);
            if (!map.TryGetValue(key, out int id)) { id = sum.Count; map[key] = id; sum.Add(Vector3.zero); cnt.Add(0); }
            sum[id] += v[i]; cnt[id]++;
            remap[i] = id;
        }
        outV = new List<Vector3>(sum.Count);
        for (int i = 0; i < sum.Count; i++) outV.Add(sum[i] / cnt[i]);
        outT = new List<int>(t.Length / 4);
        var seen = new HashSet<(int, int, int)>();
        for (int i = 0; i < t.Length; i += 3)
        {
            int a = remap[t[i]], b = remap[t[i + 1]], c = remap[t[i + 2]];
            if (a == b || b == c || a == c) continue;
            // Canonical key (rotation-invariant) to drop duplicates.
            var k = a < b && a < c ? (a, b, c) : b < a && b < c ? (b, c, a) : (c, a, b);
            if (!seen.Add(k)) continue;
            outT.Add(a); outT.Add(b); outT.Add(c);
        }
    }

    class Grid
    {
        readonly Dictionary<Vector3Int, List<int>> cells = new Dictionary<Vector3Int, List<int>>();
        readonly List<Vector3> pts; readonly float size;
        public Grid(List<Vector3> p, float s)
        {
            pts = p; size = s;
            for (int i = 0; i < p.Count; i++)
            {
                var k = Vector3Int.FloorToInt(p[i] / s);
                if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<int>();
                l.Add(i);
            }
        }
        public int Nearest(Vector3 p) => KNearest(p, 1).First().Item1;
        public IEnumerable<(int, float)> KNearest(Vector3 p, int k)
        {
            var c = Vector3Int.FloorToInt(p / size);
            var found = new List<(int, float)>();
            for (int r = 1; r < 64; r++)
            {
                found.Clear();
                for (int x = -r; x <= r; x++) for (int y = -r; y <= r; y++) for (int z = -r; z <= r; z++)
                    if (cells.TryGetValue(c + new Vector3Int(x, y, z), out var l))
                        foreach (var i in l) found.Add((i, Vector3.Distance(p, pts[i])));
                if (found.Count >= k) break;
            }
            return found.OrderBy(f => f.Item2).Take(k).ToList();
        }
    }

    static Bounds BoundsOf(IList<Vector3> v)
    {
        var b = new Bounds(v[0], Vector3.zero);
        foreach (var p in v) b.Encapsulate(p);
        return b;
    }

    static Mesh SaveMesh(Mesh mesh, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static GameObject Instantiate(string path)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        return g;
    }

    static void SetHumanoid(string path)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(path);
        if (mi && mi.animationType != ModelImporterAnimationType.Human)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.SaveAndReimport();
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
