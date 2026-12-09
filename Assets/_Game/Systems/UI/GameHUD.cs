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
    Image[] cells;
    Image refill;
    TextMeshProUGUI sizeLabel, promptLabel, hintLabel;
    CanvasGroup hintGroup, rootGroup;
    float hintTimer;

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
        var panel = Rect("Energy", transform, new Vector2(0, 0), new Vector2(60, 60), new Vector2(560, 90));
        var bg = panel.gameObject.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.04f, 0.1f, 0.55f);
        cells = new Image[5];
        for (int i = 0; i < cells.Length; i++)
        {
            var c = Rect("Cell" + i, panel, new Vector2(0, 0.5f), new Vector2(24 + i * 46, -16), new Vector2(36, 36));
            cells[i] = c.gameObject.AddComponent<Image>();
        }
        var bar = Rect("Refill", panel, new Vector2(0, 0.5f), new Vector2(24, -42), new Vector2(220, 6));
        refill = bar.gameObject.AddComponent<Image>();
        refill.color = CellOn;
        refill.type = Image.Type.Filled;
        refill.fillMethod = Image.FillMethod.Horizontal;
        refill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);

        sizeLabel = Text("Size", panel, new Vector2(0, 0.5f), new Vector2(260, 14), new Vector2(150, 40), 30, TextAlignmentOptions.Left);
        promptLabel = Text("Prompt", panel, new Vector2(0, 0.5f), new Vector2(260, -22), new Vector2(290, 30), 20, TextAlignmentOptions.Left);
        promptLabel.color = new Color(1f, 1f, 1f, 0.7f);

        // Hint line, bottom centre.
        var hint = Rect("Hint", transform, new Vector2(0.5f, 0), new Vector2(-450, 160), new Vector2(900, 60));
        hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintLabel = Text("HintText", hint, new Vector2(0, 0), Vector2.zero, new Vector2(900, 60), 30, TextAlignmentOptions.Center);
        hintLabel.rectTransform.anchorMax = Vector2.one;
        hintLabel.rectTransform.sizeDelta = Vector2.zero;
        hintGroup.alpha = 0f;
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
        sizeLabel.text = device.Size.ToString().ToUpper();
        sizeLabel.color = device.Size == PlayerSize.Small ? new Color(0.45f, 0.8f, 1f)
                        : device.Size == PlayerSize.Big ? new Color(1f, 0.62f, 0.3f) : Color.white;
        promptLabel.text = $"{ButtonPrompts.For(GameAction.Shrink)} shrink   {ButtonPrompts.For(GameAction.Grow)} grow";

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
