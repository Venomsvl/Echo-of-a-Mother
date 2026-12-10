using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-game HUD built in code: energy cells, size indicator with the button prompts for
/// shrink/grow (switching between keyboard, Xbox and PlayStation labels), and a hint line
/// that rooms can set with GameHUD.Hint("...").
/// </summary>
public class GameHUD : MonoBehaviour
{
    public SizeDevice device;

    static GameHUD instance;
    Image[] cells, hearts;
    Image refill;
    TextMeshProUGUI sizeLabel, promptLabel, hintLabel, toolLabel;
    CanvasGroup hintGroup, rootGroup;
    float hintTimer;
    RectTransform marker, markerPointer;
    CanvasGroup markerGroup;
    TextMeshProUGUI markerLabel;
    static readonly Color MarkerColor = new Color(1f, 0.72f, 0.3f);

    static readonly Color CellOn = new Color(0.35f, 0.9f, 1f);
    static readonly Color CellOff = new Color(1f, 1f, 1f, 0.15f);

    public static void Hint(string text, float seconds = 5f)
    {
        if (instance == null) return;
        instance.hintLabel.text = text;
        instance.hintTimer = seconds;
    }

    void Awake()
    {
        instance = this;
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        rootGroup = gameObject.AddComponent<CanvasGroup>();
        rootGroup.blocksRaycasts = false;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Energy cells, bottom left.
        var panel = Rect("Energy", transform, new Vector2(0, 0), new Vector2(230, 100), new Vector2(560, 90));
        var bg = panel.gameObject.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.04f, 0.1f, 0.55f);
        cells = new Image[5];
        for (int i = 0; i < cells.Length; i++)
        {
            var c = Rect("Cell" + i, panel, new Vector2(0, 0.5f), new Vector2(24 + i * 46, -16), new Vector2(36, 36));
            cells[i] = c.gameObject.AddComponent<Image>();
        }
        // Health hearts, just above the energy panel.
        var hp = Rect("Health", transform, new Vector2(0, 0), new Vector2(236, 205), new Vector2(300, 40));
        hearts = new Image[5];
        for (int i = 0; i < hearts.Length; i++)
        {
            var hr = Rect("Heart" + i, hp, new Vector2(0, 0.5f), new Vector2(14 + i * 40, 0), new Vector2(24, 24));
            hr.localRotation = Quaternion.Euler(0, 0, 45);   // a little diamond "heart" pip
            hearts[i] = hr.gameObject.AddComponent<Image>();
        }
        var bar = Rect("Refill", panel, new Vector2(0, 0.5f), new Vector2(24, -42), new Vector2(220, 6));
        refill = bar.gameObject.AddComponent<Image>();
        refill.color = CellOn;
        refill.type = Image.Type.Filled;
        refill.fillMethod = Image.FillMethod.Horizontal;
        refill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);

        sizeLabel = Text("Size", panel, new Vector2(0, 0.5f), new Vector2(260, 14), new Vector2(150, 40), 30, TextAlignmentOptions.Left);
        promptLabel = Text("Prompt", panel, new Vector2(0, 0.5f), new Vector2(260, -22), new Vector2(420, 30), 20, TextAlignmentOptions.Left);
        promptLabel.color = new Color(1f, 1f, 1f, 0.7f);
        toolLabel = Text("Tool", panel, new Vector2(0, 0.5f), new Vector2(420, 14), new Vector2(560, 40), 24, TextAlignmentOptions.Left); // beside the size readout, never below the screen edge

        // Hint line, bottom centre.
        var hint = Rect("Hint", transform, new Vector2(0.5f, 0), new Vector2(-450, 265), new Vector2(900, 60));
        hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintLabel = Text("HintText", hint, new Vector2(0, 0), Vector2.zero, new Vector2(900, 60), 30, TextAlignmentOptions.Center);
        hintLabel.rectTransform.anchorMax = Vector2.one;
        hintLabel.rectTransform.sizeDelta = Vector2.zero;
        hintGroup.alpha = 0f;

        // Objective marker: a glowing diamond over whatever Clara should head for, with the distance.
        // Off screen it slides to the edge and points the way.
        marker = Rect("ObjectiveMarker", transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
        markerGroup = marker.gameObject.AddComponent<CanvasGroup>();
        markerGroup.alpha = 0f;
        var outer = Rect("Diamond", marker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
        outer.localRotation = Quaternion.Euler(0, 0, 45);
        outer.gameObject.AddComponent<Image>().color = MarkerColor;
        var inner = Rect("Core", marker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11, 11));
        inner.localRotation = Quaternion.Euler(0, 0, 45);
        inner.gameObject.AddComponent<Image>().color = new Color(1f, 0.97f, 0.9f);
        markerPointer = Rect("Pointer", marker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));
        markerPointer.gameObject.AddComponent<Image>().color = MarkerColor;
        markerLabel = Text("Distance", marker, new Vector2(0.5f, 0.5f), new Vector2(0, -34), new Vector2(160, 30), 22, TextAlignmentOptions.Center);
        markerLabel.color = new Color(1f, 0.93f, 0.82f);
        markerLabel.outlineWidth = 0.2f;
        markerLabel.outlineColor = new Color32(0, 0, 0, 200);
    }

    void UpdateMarker()
    {
        var target = RoomDirector.MarkerTarget;
        var cam = Camera.main;
        bool show = target.HasValue && cam && device && !StorySequence.AnyPlaying && Time.timeScale > 0f;
        float dist = show ? Vector3.Distance(device.transform.position, target.Value) : 0f;
        if (show && dist < 1.6f) show = false; // you're there
        markerGroup.alpha = Mathf.MoveTowards(markerGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        if (!show) return;

        var sp = cam.WorldToScreenPoint(target.Value + Vector3.up * 1.1f);
        var c = new Vector2(Screen.width, Screen.height) * 0.5f;
        var p = new Vector2(sp.x, sp.y);
        bool behind = sp.z < 0f;
        if (behind) p = c - (p - c);
        float m = Mathf.Min(Screen.width, Screen.height) * 0.08f;
        bool off = behind || p.x < m || p.x > Screen.width - m || p.y < m || p.y > Screen.height - m;
        var d = p - c;
        if (off)
        {
            if (d.sqrMagnitude < 1f) d = Vector2.down;
            float k = Mathf.Min((c.x - m) / Mathf.Max(0.001f, Mathf.Abs(d.x)), (c.y - m) / Mathf.Max(0.001f, Mathf.Abs(d.y)));
            p = c + d * k;
        }
        marker.position = p;
        // Gentle bob so it reads as "alive".
        marker.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.06f);
        markerPointer.gameObject.SetActive(off);
        if (off)
        {
            var dir = d.normalized;
            markerPointer.anchoredPosition = dir * 26f;
            markerPointer.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 45f);
        }
        markerLabel.text = Mathf.RoundToInt(dist) + " m";
    }

    void Update()
    {
        // Hide the HUD while a cutscene is playing.
        rootGroup.alpha = Mathf.MoveTowards(rootGroup.alpha, StorySequence.AnyPlaying ? 0f : 1f, Time.unscaledDeltaTime * 4f);
        if (device == null) device = FindAnyObjectByType<SizeDevice>();
        if (device == null) return;
        for (int i = 0; i < cells.Length; i++)
        {
            bool on = i < device.Cells;
            cells[i].color = on ? CellOn : CellOff;
            cells[i].rectTransform.localScale = Vector3.one * (on ? 1f : 0.8f);
        }
        refill.fillAmount = device.Cells >= device.maxCells ? 0f : device.RefillProgress;
        var health = PlayerHealth.I;
        for (int i = 0; i < hearts.Length; i++)
        {
            bool on = health && i < health.Hearts;
            hearts[i].gameObject.SetActive(health && i < health.maxHearts);
            hearts[i].color = on ? new Color(1f, 0.3f, 0.38f) : new Color(1f, 1f, 1f, 0.15f);
            float pulse = on && health.Hearts == 1 ? 1f + Mathf.Sin(Time.time * 8f) * 0.12f : 1f;
            hearts[i].rectTransform.localScale = Vector3.one * (on ? pulse : 0.8f);
        }
        sizeLabel.text = device.Size.ToString().ToUpper();
        sizeLabel.color = device.Size == PlayerSize.Small ? new Color(0.45f, 0.8f, 1f)
                        : device.Size == PlayerSize.Big ? new Color(1f, 0.62f, 0.3f) : Color.white;
        promptLabel.text = $"{ButtonPrompts.For(GameAction.Shrink)} shrink   {ButtonPrompts.For(GameAction.Grow)} grow   {ButtonPrompts.For(GameAction.Crawl)} crawl";
        if (!SizeDevice.Equipped) { sizeLabel.text = "NO DEVICE"; sizeLabel.color = new Color(1f, 1f, 1f, 0.45f); promptLabel.text = $"{ButtonPrompts.For(GameAction.Crawl)} crawl"; }

        var belt = ToolBelt.I;
        if (belt && belt.current != Tool.None)
        {
            bool two = ToolBelt.Has(Tool.Grapple) && ToolBelt.Has(Tool.Freeze);
            string state = belt.current == Tool.Freeze && belt.Cooldown01 > 0 ? "  (recharging)" : belt.Target ? "  <color=#7CF>READY</color>" : "";
            toolLabel.text = $"{ToolBelt.Name(belt.current).ToUpper()}   {ButtonPrompts.For(GameAction.UseTool)} use" + (two ? $"   {ButtonPrompts.For(GameAction.SwitchTool)} switch" : "") + state;
            toolLabel.color = belt.current == Tool.Grapple ? new Color(0.55f, 0.9f, 1f) : new Color(1f, 0.75f, 0.3f);
        }
        else toolLabel.text = "";
        UpdateMarker();

        hintTimer -= Time.deltaTime;
        hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, hintTimer > 0f ? 1f : 0f, Time.deltaTime * 3f);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(anchor.x, anchor.y == 0.5f ? 0.5f : anchor.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static TextMeshProUGUI Text(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        var rt = Rect(name, parent, anchor, pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.fontStyle = FontStyles.Bold;
        return t;
    }
}
