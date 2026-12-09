using TMPro;
using UnityEngine;

/// <summary>Pause menu (Esc / Start): Resume, Restart room, Title. Created automatically in gameplay scenes.</summary>
public class PauseMenu : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Ensure();
        Ensure();
    }

    static void Ensure()
    {
        if (FindAnyObjectByType<PauseMenu>() || !FindAnyObjectByType<PlayerController>()) return;
        new GameObject("PauseMenu").AddComponent<PauseMenu>();
    }

    GameObject root;
    MenuList menu;
    bool paused;
    TextMeshProUGUI controls;

    void Start()
    {
        root = new GameObject("PauseUI");
        root.transform.SetParent(transform);
        UIKit.Canvas(root, 40);
        UIKit.Image(UIKit.Stretch("Dim", root.transform), new Color(0.02f, 0.01f, 0.05f, 0.75f));
        UIKit.Text(UIKit.Rect("Title", root.transform, 0.5f, 0.5f, new Vector2(0, 260), new Vector2(900, 120)), "Paused", 90, TextAlignmentOptions.Center, new Color(1f, 0.93f, 0.82f), true);
        int idx = Game.CurrentIndex;
        string where = idx >= 0 && idx < Game.FlowNames.Length ? Game.FlowNames[idx] : "";
        UIKit.Text(UIKit.Rect("Where", root.transform, 0.5f, 0.5f, new Vector2(0, 175), new Vector2(900, 60)), where, 38, TextAlignmentOptions.Center, new Color(1f, 0.78f, 0.45f)).fontStyle = FontStyles.Italic;
        controls = UIKit.Text(UIKit.Rect("Controls", root.transform, 0.5f, 0f, new Vector2(0, 90), new Vector2(1600, 60)), "", 28, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.6f));
        var list = UIKit.Rect("Menu", root.transform, 0.5f, 0.5f, new Vector2(0, 110), new Vector2(900, 400), new Vector2(0.5f, 1f));
        menu = list.gameObject.AddComponent<MenuList>();
        menu.Add("Resume", () => SetPaused(false));
        menu.Add("Restart room", () => { SetPaused(false); Game.I.Restart(); });
        menu.Add("Quit to title", () => { SetPaused(false); Game.I.Load("Title"); });
        menu.onCancel = () => SetPaused(false);
        menu.Build();
        root.SetActive(false);
        menu.enabled = false;
    }

    void Update()
    {
        if (!paused && GameInput.Pause.WasPressedThisFrame()) SetPaused(true);
        else if (paused && GameInput.UI["Unpause"].WasPressedThisFrame()) SetPaused(false);
    }

    void SetPaused(bool on)
    {
        paused = on;
        root.SetActive(on);
        if (on && controls) controls.text = RoomDirector.Format("{Shrink} shrink     {Grow} grow     {Jump} jump     {Crawl} crawl     {Interact} interact");
        menu.enabled = on;
        Time.timeScale = on ? 0f : 1f;
        AudioListener.pause = on;
        if (!on) GameInput.UseMenus(false);
    }
}
