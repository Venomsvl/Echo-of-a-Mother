using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent game manager (created automatically): scene flow with fades, music with crossfades,
/// subtitles + letterbox for cutscenes, room title cards and the boss health bar.
/// </summary>
public class Game : MonoBehaviour
{
    /// <summary>Story order. Each entry is a scene in Assets/_Game/Scenes/Game.</summary>
    public static readonly string[] Flow = { "Title", "Home", "Room01", "Room02", "Room03", "Room04", "Ending" };

    public static Game I { get; private set; }

    CanvasGroup fader;
    RectTransform barTop, barBottom;
    TextMeshProUGUI speakerLabel, lineLabel, cardTitle, cardSub;
    CanvasGroup subtitleGroup, cardGroup, bossGroup;
    TextMeshProUGUI bossName;
    Image bossFill;
    AudioSource musicA, musicB;
    bool aIsActive = true;
    float letterboxTarget, letterbox;
    bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("Game");
        DontDestroyOnLoad(go);
        go.AddComponent<Game>();
    }

    void Awake()
    {
        I = this;
        UIKit.Canvas(gameObject, 50);

        // Letterbox bars (cutscenes).
        barTop = UIKit.Rect("BarTop", transform, 0.5f, 1f, Vector2.zero, new Vector2(4000, 0), new Vector2(0.5f, 1f));
        UIKit.Image(barTop, Color.black);
        barBottom = UIKit.Rect("BarBottom", transform, 0.5f, 0f, Vector2.zero, new Vector2(4000, 0), new Vector2(0.5f, 0f));
        UIKit.Image(barBottom, Color.black);

        // Subtitles.
        var sub = UIKit.Rect("Subtitles", transform, 0.5f, 0f, new Vector2(0, 40), new Vector2(1500, 150), new Vector2(0.5f, 0f));
        subtitleGroup = sub.gameObject.AddComponent<CanvasGroup>();
        subtitleGroup.alpha = 0;
        speakerLabel = UIKit.Text(UIKit.Rect("Speaker", sub, 0.5f, 1f, Vector2.zero, new Vector2(1500, 44), new Vector2(0.5f, 1f)), "", 32, TextAlignmentOptions.Center, new Color(1f, 0.78f, 0.45f), true);
        lineLabel = UIKit.Text(UIKit.Rect("Line", sub, 0.5f, 1f, new Vector2(0, -46), new Vector2(1500, 104), new Vector2(0.5f, 1f)), "", 38, TextAlignmentOptions.Top);

        // Room title card.
        var card = UIKit.Rect("TitleCard", transform, 0.5f, 0.62f, Vector2.zero, new Vector2(1600, 220));
        cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        cardGroup.alpha = 0;
        cardTitle = UIKit.Text(UIKit.Rect("Title", card, 0.5f, 1f, Vector2.zero, new Vector2(1600, 120), new Vector2(0.5f, 1f)), "", 92, TextAlignmentOptions.Center, Color.white, true);
        cardTitle.characterSpacing = 8;
        cardSub = UIKit.Text(UIKit.Rect("Sub", card, 0.5f, 0f, Vector2.zero, new Vector2(1600, 80), new Vector2(0.5f, 0f)), "", 38, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.8f));
        cardSub.fontStyle = FontStyles.Italic;

        // Boss bar.
        var boss = UIKit.Rect("BossBar", transform, 0.5f, 1f, new Vector2(0, -70), new Vector2(900, 70), new Vector2(0.5f, 1f));
        bossGroup = boss.gameObject.AddComponent<CanvasGroup>();
        bossGroup.alpha = 0;
        bossName = UIKit.Text(UIKit.Rect("Name", boss, 0.5f, 1f, Vector2.zero, new Vector2(900, 40), new Vector2(0.5f, 1f)), "", 30, TextAlignmentOptions.Center, Color.white, true);
        UIKit.Image(UIKit.Rect("Back", boss, 0.5f, 0f, Vector2.zero, new Vector2(900, 18), new Vector2(0.5f, 0f)), new Color(0, 0, 0, 0.6f));
        bossFill = UIKit.Image(UIKit.Rect("Fill", boss, 0.5f, 0f, new Vector2(0, 3), new Vector2(892, 12), new Vector2(0.5f, 0f)), new Color(1f, 0.35f, 0.45f));
        bossFill.type = Image.Type.Filled;
        bossFill.fillMethod = Image.FillMethod.Horizontal;

        // Fader on top of everything.
        var f = UIKit.Stretch("Fader", transform);
        UIKit.Image(f, Color.black);
        fader = f.gameObject.AddComponent<CanvasGroup>();
        fader.alpha = 1f;
        fader.blocksRaycasts = false;

        musicA = gameObject.AddComponent<AudioSource>();
        musicB = gameObject.AddComponent<AudioSource>();
        foreach (var m in new[] { musicA, musicB }) { m.loop = true; m.playOnAwake = false; m.volume = 0f; m.spatialBlend = 0f; }

        SceneManager.sceneLoaded += (s, mode) => { if (!loading) StartCoroutine(Fade(0f, 1.2f)); };
    }

    void Update()
    {
        letterbox = Mathf.MoveTowards(letterbox, letterboxTarget, Time.unscaledDeltaTime * 2.5f);
        float h = Mathf.SmoothStep(0, 1, letterbox) * 120f;
        barTop.sizeDelta = barBottom.sizeDelta = new Vector2(4000, h);
    }

    // ------------------------------------------------------------ flow
    public static int CurrentIndex => System.Array.IndexOf(Flow, SceneManager.GetActiveScene().name);

    public void Next() => Load(Mathf.Clamp(CurrentIndex + 1, 0, Flow.Length - 1));
    public void Restart() => Load(Mathf.Max(0, CurrentIndex));
    public void Load(int index) { if (!loading) StartCoroutine(LoadRoutine(Flow[index])); }
    public void Load(string scene) { if (!loading) StartCoroutine(LoadRoutine(scene)); }

    IEnumerator LoadRoutine(string scene)
    {
        loading = true;
        Time.timeScale = 1f;
        SetLetterbox(false);
        HideSubtitle();
        ShowBoss(null);
        yield return Fade(1f, 0.8f);
        var op = SceneManager.LoadSceneAsync(scene);
        while (!op.isDone) yield return null;
        yield return null;
        loading = false;
        yield return Fade(0f, 1.2f);
    }

    public IEnumerator Fade(float to, float seconds)
    {
        float from = fader.alpha;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            fader.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / seconds));
            yield return null;
        }
        fader.alpha = to;
    }

    public void FadeTo(float alpha, float seconds) => StartCoroutine(Fade(alpha, seconds));

    // ------------------------------------------------------------ music
    public void PlayMusic(AudioClip clip, float volume = 0.55f, float fade = 2f)
    {
        var current = aIsActive ? musicA : musicB;
        if (clip != null && current.clip == clip && current.isPlaying) return;
        var next = aIsActive ? musicB : musicA;
        aIsActive = !aIsActive;
        next.clip = clip;
        if (clip) next.Play();
        StartCoroutine(Crossfade(current, next, volume, fade));
    }

    IEnumerator Crossfade(AudioSource from, AudioSource to, float volume, float seconds)
    {
        float v0 = from.volume;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = t / seconds;
            from.volume = Mathf.Lerp(v0, 0f, k);
            to.volume = Mathf.Lerp(0f, volume, k);
            yield return null;
        }
        from.volume = 0f; from.Stop();
        to.volume = volume;
    }

    // ------------------------------------------------------------ cutscene UI
    public void SetLetterbox(bool on) => letterboxTarget = on ? 1f : 0f;

    public void ShowSubtitle(string speaker, string line)
    {
        speakerLabel.text = speaker ?? "";
        lineLabel.text = line ?? "";
        if (subRoutine != null) StopCoroutine(subRoutine);
        subRoutine = StartCoroutine(SubFade(1f));
    }

    public void HideSubtitle() { if (!subtitleGroup) return; if (subRoutine != null) StopCoroutine(subRoutine); subRoutine = StartCoroutine(SubFade(0f)); }
    Coroutine subRoutine;

    IEnumerator SubFade(float to)
    {
        while (!Mathf.Approximately(subtitleGroup.alpha, to))
        {
            subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, to, Time.unscaledDeltaTime * 5f);
            yield return null;
        }
    }

    public IEnumerator TitleCard(string title, string subtitle, float hold = 2.6f)
    {
        cardTitle.text = title;
        cardSub.text = subtitle;
        for (float t = 0; t < 1f; t += Time.deltaTime * 1.5f) { cardGroup.alpha = t; yield return null; }
        cardGroup.alpha = 1;
        yield return new WaitForSeconds(hold);
        for (float t = 1; t > 0f; t -= Time.deltaTime * 1.2f) { cardGroup.alpha = t; yield return null; }
        cardGroup.alpha = 0;
    }

    /// <summary>Shows the boss bar (name null hides it).</summary>
    public void ShowBoss(string name, float health01 = 1f)
    {
        if (bossGroup == null) return;
        bossGroup.alpha = string.IsNullOrEmpty(name) ? 0f : 1f;
        if (!string.IsNullOrEmpty(name)) bossName.text = name;
        bossFill.fillAmount = health01;
    }
}
