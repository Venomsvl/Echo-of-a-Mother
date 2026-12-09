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

    void Start()
    {
        root = new GameObject("PauseUI");
        root.transform.SetParent(transform);
        UIKit.Canvas(root, 40);
        UIKit.Image(UIKit.Stretch("Dim", root.transform), new Color(0.02f, 0.01f, 0.05f, 0.75f));
        UIKit.Text(UIKit.Rect("Title", root.transform, 0.5f, 0.5f, new Vector2(0, 230), new Vector2(900, 120)), "Paused", 90, TextAlignmentOptions.Center, new Color(1f, 0.93f, 0.82f), true);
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
        menu.enabled = on;
        Time.timeScale = on ? 0f : 1f;
        AudioListener.pause = on;
        if (!on) GameInput.UseMenus(false);
    }
}
