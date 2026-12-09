using System;
using UnityEngine;

/// <summary>
/// The player's choices for how Clara looks. Saved between sessions and applied
/// everywhere Clara appears: gameplay, cutscenes and the Shadow.
/// </summary>
[Serializable]
public class CharacterProfile
{
    const string SaveKey = "Clara.Appearance.v2"; // v2: the Ch22 Clara, option 1 = her original look

    public int skinTone = 0;
    public int hairStyle = 0;
    public int hairColor = 0;
    public int outfitColor = 0;
    public bool glasses = false;
    public bool labCoat = true;
    public int topColor = 0;
    public int pantsColor = 0;
    public int shoesColor = 0;

    // Palettes the character creator cycles through.
    // Tints multiply her own textures, so white (option 1) is her original look and every face detail stays.
    public static readonly Color[] SkinTones =
    {
        Color.white, new Color(1f, 0.93f, 0.86f), new Color(0.9f, 0.78f, 0.66f),
        new Color(0.76f, 0.6f, 0.47f), new Color(0.6f, 0.45f, 0.34f), new Color(0.46f, 0.33f, 0.25f),
    };
    public static readonly Color[] HairColors =
    {
        Color.white, new Color(0.35f, 0.25f, 0.18f), new Color(0.12f, 0.1f, 0.09f),
        new Color(1.5f, 1.2f, 0.75f), new Color(1.1f, 0.5f, 0.3f), new Color(1.3f, 1.3f, 1.35f),
    };
    public static readonly Color[] OutfitColors =
    {
        new Color(0.27f, 0.42f, 0.75f), new Color(0.62f, 0.3f, 0.55f), new Color(0.3f, 0.55f, 0.45f),
        new Color(0.85f, 0.55f, 0.25f), new Color(0.22f, 0.22f, 0.28f), new Color(0.8f, 0.3f, 0.3f),
    };

    public static readonly Color[] TopColors =
    {
        Color.white, new Color(0.3f, 0.3f, 0.33f), new Color(0.95f, 0.8f, 0.45f),
        new Color(0.9f, 0.6f, 0.7f), new Color(0.5f, 0.72f, 0.9f), new Color(0.6f, 0.8f, 0.55f),
    };
    public static readonly Color[] PantsColors =
    {
        Color.white, new Color(0.45f, 0.45f, 0.5f), new Color(1.6f, 1.35f, 1.0f),
        new Color(0.7f, 1.0f, 0.75f), new Color(1.3f, 0.8f, 0.8f), new Color(0.35f, 0.35f, 0.38f),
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
