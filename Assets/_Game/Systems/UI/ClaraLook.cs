using UnityEngine;

/// <summary>
/// Customization for the Ch22 Clara model: tints skin, hair and outfit materials (matched by
/// material name keywords) from CharacterProfile, and adds optional glasses on the head bone.
/// The Shadow version paints everything near-black with glowing eyes.
/// </summary>
public class ClaraLook : MonoBehaviour
{
    public string[] skinKeys = { "body", "skin", "face", "head", "arm", "leg" };
    public string[] hairKeys = { "hair", "brow", "lash" };
    public string[] outfitKeys = { "top", "shirt", "cloth", "jacket", "pant", "short", "skirt", "dress", "outfit", "suit", "shoe", "boot" };
    public bool shadowVersion;
    public Color shadowColor = new Color(0.03f, 0.02f, 0.06f);

    GameObject glasses;
    MaterialPropertyBlock block;

    void OnEnable()
    {
        CharacterProfile.Changed += Apply;
        Apply(CharacterProfile.Current);
    }

    void OnDisable() => CharacterProfile.Changed -= Apply;

    public void Apply(CharacterProfile p)
    {
        block ??= new MaterialPropertyBlock();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || (glasses && r.transform.IsChildOf(glasses.transform))) continue;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                string n = (mats[i].name + " " + r.name).ToLowerInvariant();
                string mn = mats[i].name.ToLowerInvariant();
                Color? c = null;
                if (shadowVersion) c = shadowColor;
                // The rigged model names its parts explicitly (Clara_Skin, Clara_Jacket, ...).
                else if (mn.EndsWith("_skin")) c = p.Skin;
                else if (mn.EndsWith("_hair")) c = p.Hair;
                else if (mn.EndsWith("_jacket")) c = p.Outfit;
                else if (mn.EndsWith("_top")) c = p.Top;
                else if (mn.EndsWith("_pants")) c = p.Pants;
                else if (mn.EndsWith("_shoes")) c = p.Shoes;
                else if (Has(n, hairKeys)) c = p.Hair;
                else if (Has(n, outfitKeys)) c = p.Outfit;
                else if (Has(n, skinKeys)) c = Color.Lerp(Color.white, p.Skin, 0.85f);
                r.GetPropertyBlock(block, i);
                if (c.HasValue)
                {
                    block.SetColor("_BaseColor", c.Value);
                    block.SetColor("_Color", c.Value);
                }
                else block.Clear();
                r.SetPropertyBlock(block, i);
            }
        }
        EnsureGlasses();
        if (glasses) glasses.SetActive(p.glasses && !shadowVersion);
    }

    static bool Has(string n, string[] keys)
    {
        foreach (var k in keys) if (n.Contains(k)) return true;
        return false;
    }

    void EnsureGlasses()
    {
        if (glasses) return;
        var anim = GetComponentInChildren<Animator>();
        var head = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
        if (!head) return;
        glasses = new GameObject("Glasses");
        glasses.transform.SetParent(head, false);
        // Head bone space: up = Y, forward = Z for Mixamo rigs. Scale by the bone's world scale.
        float s = 1f / Mathf.Max(0.0001f, head.lossyScale.y) * transform.lossyScale.y;
        glasses.transform.localPosition = new Vector3(0, 0.075f, 0.085f) * s;
        glasses.transform.localScale = Vector3.one * s;
        var frame = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        frame.SetColor("_BaseColor", new Color(0.1f, 0.08f, 0.1f));
        frame.SetFloat("_Smoothness", 0.8f);
        Part(PrimitiveType.Cylinder, new Vector3(-0.033f, 0, 0), new Vector3(0.042f, 0.003f, 0.042f), new Vector3(90, 0, 0), frame);
        Part(PrimitiveType.Cylinder, new Vector3(0.033f, 0, 0), new Vector3(0.042f, 0.003f, 0.042f), new Vector3(90, 0, 0), frame);
        Part(PrimitiveType.Cube, new Vector3(0, 0.004f, 0.002f), new Vector3(0.024f, 0.005f, 0.005f), Vector3.zero, frame);
    }

    void Part(PrimitiveType t, Vector3 pos, Vector3 scale, Vector3 euler, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(glasses.transform, false);
        g.transform.localPosition = pos;
        g.transform.localEulerAngles = euler;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        g.layer = gameObject.layer;
    }
}
