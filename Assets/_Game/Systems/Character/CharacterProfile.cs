using System;
using UnityEngine;

/// <summary>
/// The player's choices for how Clara looks. Saved between sessions and applied
/// everywhere Clara appears: gameplay, cutscenes and the Shadow.
/// </summary>
[Serializable]
public class CharacterProfile
{
    const string SaveKey = "Clara.Appearance";

    public int skinTone = 2;
    public int hairStyle = 0;
    public int hairColor = 1;
    public int outfitColor = 0;
    public bool glasses = true;
    public bool labCoat = true;
    public int topColor = 0;
    public int pantsColor = 0;
    public int shoesColor = 0;

    // Palettes the character creator cycles through.
    public static readonly Color[] SkinTones =
    {
        new Color(0.98f, 0.85f, 0.74f), new Color(0.93f, 0.76f, 0.62f), new Color(0.82f, 0.62f, 0.47f),
        new Color(0.66f, 0.46f, 0.32f), new Color(0.48f, 0.32f, 0.22f), new Color(0.33f, 0.22f, 0.15f),
    };
    public static readonly Color[] HairColors =
    {
        new Color(0.08f, 0.06f, 0.05f), new Color(0.3f, 0.18f, 0.1f), new Color(0.55f, 0.33f, 0.16f),
        new Color(0.85f, 0.68f, 0.38f), new Color(0.6f, 0.2f, 0.12f), new Color(0.75f, 0.75f, 0.78f),
    };
    public static readonly Color[] OutfitColors =
    {
        new Color(0.27f, 0.42f, 0.75f), new Color(0.62f, 0.3f, 0.55f), new Color(0.3f, 0.55f, 0.45f),
        new Color(0.85f, 0.55f, 0.25f), new Color(0.22f, 0.22f, 0.28f), new Color(0.8f, 0.3f, 0.3f),
    };

    public static readonly Color[] TopColors =
    {
        new Color(0.93f, 0.91f, 0.87f), new Color(0.15f, 0.15f, 0.17f), new Color(0.95f, 0.78f, 0.35f),
        new Color(0.85f, 0.55f, 0.65f), new Color(0.45f, 0.7f, 0.85f), new Color(0.55f, 0.75f, 0.5f),
    };
    public static readonly Color[] PantsColors =
    {
        new Color(0.32f, 0.36f, 0.3f), new Color(0.2f, 0.24f, 0.36f), new Color(0.12f, 0.12f, 0.14f),
        new Color(0.72f, 0.64f, 0.5f), new Color(0.45f, 0.3f, 0.22f), new Color(0.6f, 0.62f, 0.66f),
    };
    public static readonly Color[] ShoesColors =
    {
        new Color(0.95f, 0.95f, 0.95f), new Color(0.12f, 0.12f, 0.13f), new Color(0.85f, 0.25f, 0.25f),
        new Color(0.3f, 0.45f, 0.8f), new Color(0.55f, 0.38f, 0.25f), new Color(0.95f, 0.8f, 0.3f),
    };

    public Color Top => TopColors[Mathf.Clamp(topColor, 0, TopColors.Length - 1)];
    public Color Pants => PantsColors[Mathf.Clamp(pantsColor, 0, PantsColors.Length - 1)];
    public Color Shoes => ShoesColors[Mathf.Clamp(shoesColor, 0, ShoesColors.Length - 1)];
    public Color Skin => SkinTones[Mathf.Clamp(skinTone, 0, SkinTones.Length - 1)];
    public Color Hair => HairColors[Mathf.Clamp(hairColor, 0, HairColors.Length - 1)];
    public Color Outfit => OutfitColors[Mathf.Clamp(outfitColor, 0, OutfitColors.Length - 1)];

    static CharacterProfile current;

    /// <summary>Raised whenever the saved appearance changes, so every Clara in the scene can update.</summary>
    public static event Action<CharacterProfile> Changed;

    public static CharacterProfile Current
    {
        get
        {
            if (current == null) current = Load();
            return current;
        }
    }

    static CharacterProfile Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return new CharacterProfile();
        try { return JsonUtility.FromJson<CharacterProfile>(json); }
        catch { return new CharacterProfile(); }
    }

    public static void Save(CharacterProfile profile)
    {
        current = profile;
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(profile));
        PlayerPrefs.Save();
        Changed?.Invoke(profile);
    }

    public CharacterProfile Clone() => (CharacterProfile)MemberwiseClone();
}
