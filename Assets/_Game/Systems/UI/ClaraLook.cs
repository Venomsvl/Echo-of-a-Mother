using UnityEngine;

/// <summary>
/// Customization for Clara (the Ch22 model, used exactly as supplied). Each part of her is its own
/// mesh: Ch22_Body (skin and face), Ch22_Hair / Ch22_Eyelashes, Ch22_Shirt, Ch22_Pants, Ch22_Sneakers.
/// The chosen colours are applied as a gentle tint that multiplies her own textures, so her face,
/// eyes and clothing detail are never replaced. Option 1 of every choice is white = her original look.
/// The Shadow version paints everything near-black.
/// </summary>
public class ClaraLook : MonoBehaviour
{
    public bool shadowVersion;
    public Color shadowColor = new Color(0.03f, 0.02f, 0.06f);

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
            if (r is ParticleSystemRenderer) continue;
            string n = r.name.ToLowerInvariant();
            Color? c = null;
            if (shadowVersion) c = shadowColor;
            else if (n.Contains("hair") || n.Contains("lash")) c = p.Hair;
            else if (n.Contains("shirt") || n.Contains("top")) c = p.Top;
            else if (n.Contains("pant")) c = p.Pants;
            else if (n.Contains("body")) c = p.Skin;
            for (int i = 0; i < r.sharedMaterials.Length; i++)
            {
                r.GetPropertyBlock(block, i);
                if (c.HasValue) { block.SetColor("_BaseColor", c.Value); block.SetColor("_Color", c.Value); }
                else block.Clear();
                r.SetPropertyBlock(block, i);
            }
        }
    }
}
