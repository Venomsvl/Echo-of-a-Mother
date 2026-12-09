using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Title screen: slow orbiting camera over the home, the game title, and a menu with
/// New Game / Customize Clara / Quit. The customizer shows Clara on a turntable with live options.
/// </summary>
public class TitleScreen : MonoBehaviour
{
    public AudioClip music;
    public AudioClip moveSound, submitSound;
    public Transform cameraPivot;      // the camera orbits this point
    public float orbitSpeed = 3f;
    public Transform customizeShot;    // camera framing for the character creator
    public Transform claraPreview;     // model shown in the creator

    MenuList mainMenu, creator;
    CanvasGroup mainGroup, creatorGroup;
    Camera cam;
    bool customizing;
    CharacterProfile editing;

    void Start()
    {
        cam = Camera.main;
        Game.I.PlayMusic(music, 0.6f);
        if (claraPreview) claraPreview.gameObject.SetActive(false);

        var root = new GameObject("TitleUI");
        UIKit.Canvas(root, 20);

        // Main menu.
        var main = UIKit.Stretch("Main", root.transform);
        mainGroup = main.gameObject.AddComponent<CanvasGroup>();
        var vignette = UIKit.Rect("Shade", main, 0f, 0.5f, Vector2.zero, new Vector2(1250, 1400), new Vector2(0f, 0.5f));
        UIKit.Image(vignette, new Color(0.04f, 0.02f, 0.08f, 0.55f));
        var title = UIKit.Text(UIKit.Rect("Title", main, 0f, 0.5f, new Vector2(230, 260), new Vector2(1000, 260), new Vector2(0f, 0.5f)),
            "Echo of a\nMother", 120, TextAlignmentOptions.Left, new Color(1f, 0.93f, 0.82f), true);
        title.lineSpacing = -18;
        UIKit.Text(UIKit.Rect("Tag", main, 0f, 0.5f, new Vector2(236, 90), new Vector2(1000, 60), new Vector2(0f, 0.5f)),
            "Shrink. Grow. Remember.", 36, TextAlignmentOptions.Left, new Color(1f, 0.78f, 0.5f, 0.85f)).fontStyle = FontStyles.Italic;
        var list = UIKit.Rect("Menu", main, 0f, 0.5f, new Vector2(240, -10), new Vector2(900, 400), new Vector2(0f, 1f));
        mainMenu = list.gameObject.AddComponent<MenuList>();
        mainMenu.moveSound = moveSound; mainMenu.submitSound = submitSound;
        if (Game.SavedProgress >= 2)
            mainMenu.Add("Continue  <size=60%><alpha=#99>" + Game.FlowNames[Game.SavedProgress] + "</size>", () => StartCoroutine(StartGame(Game.SavedProgress)));
        mainMenu.Add("New Game", () => StartCoroutine(StartGame(1)));
        mainMenu.Add("Customize Clara", () => SetCustomize(true));
        mainMenu.Add("Quit", Quit);
        mainMenu.Build();
        foreach (var it in mainMenu.items) { it.text.alignment = TextAlignmentOptions.Left; it.rect.pivot = new Vector2(0f, 1f); it.rect.anchorMin = it.rect.anchorMax = new Vector2(0f, 1f); }

        UIKit.Text(UIKit.Rect("Footer", main, 0.5f, 0f, new Vector2(0, 30), new Vector2(1800, 40), new Vector2(0.5f, 0f)),
            "Keyboard & mouse, Xbox, PS4 and PS5 controllers supported", 22, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.4f));

        // Character creator.
        var cre = UIKit.Stretch("Creator", root.transform);
        creatorGroup = cre.gameObject.AddComponent<CanvasGroup>();
        UIKit.Image(UIKit.Rect("Panel", cre, 0f, 0.5f, Vector2.zero, new Vector2(1000, 1400), new Vector2(0f, 0.5f)), new Color(0.04f, 0.02f, 0.08f, 0.6f));
        UIKit.Text(UIKit.Rect("Head", cre, 0f, 0.5f, new Vector2(240, 330), new Vector2(800, 100), new Vector2(0f, 0.5f)), "Dr. Clara Wren", 72, TextAlignmentOptions.Left, new Color(1f, 0.93f, 0.82f), true);
        UIKit.Text(UIKit.Rect("Sub", cre, 0f, 0.5f, new Vector2(242, 265), new Vector2(800, 50), new Vector2(0f, 0.5f)), "Make her yours. Your choices follow her everywhere.", 28, TextAlignmentOptions.Left, new Color(1f, 1f, 1f, 0.6f));
        var clist = UIKit.Rect("Options", cre, 0f, 0.5f, new Vector2(200, 190), new Vector2(800, 600), new Vector2(0f, 1f));
        editing = CharacterProfile.Current.Clone();
        creator = clist.gameObject.AddComponent<MenuList>();
        creator.fontSize = 34; creator.spacing = 54;
        creator.moveSound = moveSound; creator.submitSound = submitSound;
        creator.AddOption("Skin tone", () => (editing.skinTone + 1) + " / " + CharacterProfile.SkinTones.Length, d => { editing.skinTone = Wrap(editing.skinTone + d, CharacterProfile.SkinTones.Length); Preview(); });
        creator.AddOption("Hair colour", () => (editing.hairColor + 1) + " / " + CharacterProfile.HairColors.Length, d => { editing.hairColor = Wrap(editing.hairColor + d, CharacterProfile.HairColors.Length); Preview(); });
        creator.AddOption("Jacket", () => (editing.outfitColor + 1) + " / " + CharacterProfile.OutfitColors.Length, d => { editing.outfitColor = Wrap(editing.outfitColor + d, CharacterProfile.OutfitColors.Length); Preview(); });
        creator.AddOption("Top", () => (editing.topColor + 1) + " / " + CharacterProfile.TopColors.Length, d => { editing.topColor = Wrap(editing.topColor + d, CharacterProfile.TopColors.Length); Preview(); });
        creator.AddOption("Pants", () => (editing.pantsColor + 1) + " / " + CharacterProfile.PantsColors.Length, d => { editing.pantsColor = Wrap(editing.pantsColor + d, CharacterProfile.PantsColors.Length); Preview(); });
        creator.AddOption("Shoes", () => (editing.shoesColor + 1) + " / " + CharacterProfile.ShoesColors.Length, d => { editing.shoesColor = Wrap(editing.shoesColor + d, CharacterProfile.ShoesColors.Length); Preview(); });
        creator.AddOption("Glasses", () => editing.glasses ? "On" : "Off", d => { editing.glasses = !editing.glasses; Preview(); });
        creator.Add("Done", () => { CharacterProfile.Save(editing); SetCustomize(false); });
        creator.onCancel = () => { CharacterProfile.Save(CharacterProfile.Current); SetCustomize(false); };
        creator.Build();
        foreach (var it in creator.items) { it.text.alignment = TextAlignmentOptions.Left; it.rect.pivot = new Vector2(0f, 1f); it.rect.anchorMin = it.rect.anchorMax = new Vector2(0f, 1f); }

        SetCustomize(false);
    }

    static int Wrap(int v, int n) => (v % n + n) % n;

    void Preview()
    {
        if (!claraPreview) return;
        foreach (var look in claraPreview.GetComponentsInChildren<ClaraLook>()) look.Apply(editing);
    }

    void SetCustomize(bool on)
    {
        customizing = on;
        editing = CharacterProfile.Current.Clone();
        mainMenu.enabled = !on;
        creator.enabled = on;
        mainGroup.alpha = on ? 0 : 1;
        creatorGroup.alpha = on ? 1 : 0;
        if (claraPreview) claraPreview.gameObject.SetActive(on);
        Preview();
        if (!on) GameInput.UseMenus(true); // keep menu controls while on the title
    }

    void Update()
    {
        if (!cam) return;
        if (customizing && customizeShot)
        {
            cam.transform.position = Vector3.Lerp(cam.transform.position, customizeShot.position, Time.deltaTime * 3f);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, customizeShot.rotation, Time.deltaTime * 3f);
            if (claraPreview) claraPreview.Rotate(0, 25f * Time.deltaTime, 0);
        }
        else if (cameraPivot)
        {
            cameraPivot.Rotate(0, orbitSpeed * Time.deltaTime, 0);
            cam.transform.position = Vector3.Lerp(cam.transform.position, cameraPivot.GetChild(0).position, Time.deltaTime * 2f);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, cameraPivot.GetChild(0).rotation, Time.deltaTime * 2f);
        }
    }

    IEnumerator StartGame(int index)
    {
        mainMenu.enabled = false;
        GameInput.UseMenus(false);
        yield return null;
        Game.I.Load(index);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
