using UnityEngine;

/// <summary>
/// Applies the saved CharacterProfile to a character model. Works with any rig:
/// assign the renderers for skin, hair and outfit, the hairstyle objects (one active at a time),
/// and the optional glasses and lab coat objects.
/// Set "shadowVersion" for the Shadow: it keeps Clara's shape and hairstyle but in dark material.
/// </summary>
public class CharacterAppearance : MonoBehaviour
{
    [Header("Renderers (the material slot index is used on each)")]
    public RendererSlot[] skin;
    public RendererSlot[] hair;
    public RendererSlot[] outfit;

    [Header("Swappable parts")]
    public GameObject[] hairStyles;
    public GameObject glasses;
    public GameObject labCoat;

    [Header("Shadow")]
    public bool shadowVersion;
    public Color shadowColor = new Color(0.04f, 0.03f, 0.08f);

    [System.Serializable]
    public struct RendererSlot
    {
        public Renderer renderer;
        public int materialIndex;
    }

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    MaterialPropertyBlock block;

    void OnEnable()
    {
        CharacterProfile.Changed += Apply;
        Apply(CharacterProfile.Current);
    }

    void OnDisable() => CharacterProfile.Changed -= Apply;

    public void Apply(CharacterProfile p)
    {
        if (p == null) return;
        Paint(skin, shadowVersion ? shadowColor : p.Skin);
        Paint(hair, shadowVersion ? shadowColor : p.Hair);
        Paint(outfit, shadowVersion ? shadowColor : p.Outfit);

        if (hairStyles != null)
            for (int i = 0; i < hairStyles.Length; i++)
                if (hairStyles[i]) hairStyles[i].SetActive(i == Mathf.Clamp(p.hairStyle, 0, hairStyles.Length - 1));
        if (glasses) glasses.SetActive(p.glasses);
        if (labCoat) labCoat.SetActive(p.labCoat);
    }

    void Paint(RendererSlot[] slots, Color c)
    {
        if (slots == null) return;
        block ??= new MaterialPropertyBlock();
        foreach (var s in slots)
        {
            if (s.renderer == null) continue;
            s.renderer.GetPropertyBlock(block, s.materialIndex);
            block.SetColor(BaseColor, c);
            s.renderer.SetPropertyBlock(block, s.materialIndex);
        }
    }
}
