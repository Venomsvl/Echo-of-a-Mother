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

    /// <summary>Names shown to the player (Continue option, journey cards).</summary>
    public static readonly string[] FlowNames = { "Title", "Home", "The Future Lab", "The Jungle", "The Stopped Courtyard", "The Pillow Fort", "Ending" };

    public static Game I { get; private set; }

    CanvasGroup fader, journeyGroup;
    Image faderImage;
    TextMeshProUGUI journeyLine, journeyPlace;
    RectTransform barTop, barBottom;
    TextMeshProUGUI speakerLabel, lineLabel, cardTitle, cardSub;
    CanvasGroup subtitleGroup, cardGroup, bossGroup;
    TextMeshProUGUI bossName;
    Image bossFill;
    AudioSource musicA, musicB;
    /// <summary>Overall level of every sound effect (music is separate).</summary>
    public const float SfxVolume = 0.45f;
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
        var sub = UIKit.Rect("Subtitles", transform, 0.5f, 0f, new Vector2(0, 135), new Vector2(1500, 150), new Vector2(0.5f, 0f)); // clear of the letterbox bar, room for two lines
        subtitleGroup = sub.gameObject.AddComponent<CanvasGroup>();
        subtitleGroup.alpha = 0;
        speakerLabel = UIKit.Text(UIKit.Rect("Speaker", sub, 0.5f, 1f, Vector2.zero, new Vector2(1500, 44), new Vector2(0.5f, 1f)), "", 32, TextAlignmentOptions.Center, new Color(1f, 0.78f, 0.45f), true);
        lineLabel = UIKit.Text(UIKit.Rect("Line", sub, 0.5f, 1f, new Vector2(0, -46), new Vector2(1360, 104), new Vector2(0.5f, 1f)), "", 36, TextAlignmentOptions.Top);

        // Room title card.
        var card = UIKit.Rect("TitleCard", transform, 0.5f, 0.62f, Vector2.zero, new Vector2(1600, 220));
        cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        cardGroup.alpha = 0;
        cardTitle = UIKit.Text(UIKit.Rect("Title", card, 0.5f, 1f, Vector2.zero, new Vector2(1600, 120), new Vector2(0.5f, 1f)), "", 92, TextAlignmentOptions.Center, Color.white, true);
        cardTitle.characterSpacing = 8;
        cardSub = UIKit.Text(UIKit.Rect("Sub", card, 0.5f, 0f, Vector2.zero, new Vector2(1600, 80), new Vector2(0.5f, 0f)), "", 38, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.8f));
        cardSub.fontStyle = FontStyles.Italic;

        // Boss bar.
        // Short bar (520 wide). The fill is sized by width, not an Image fill (which needs a sprite and showed a part-empty bar).
        var boss = UIKit.Rect("BossBar", transform, 0.5f, 1f, new Vector2(0, -70), new Vector2(520, 70), new Vector2(0.5f, 1f));
        bossGroup = boss.gameObject.AddComponent<CanvasGroup>();
        bossGroup.alpha = 0;
        bossName = UIKit.Text(UIKit.Rect("Name", boss, 0.5f, 1f, Vector2.zero, new Vector2(520, 40), new Vector2(0.5f, 1f)), "", 28, TextAlignmentOptions.Center, Color.white, true);
        UIKit.Image(UIKit.Rect("Back", boss, 0.5f, 0f, Vector2.zero, new Vector2(520, 16), new Vector2(0.5f, 0f)), new Color(0, 0, 0, 0.6f));
        bossFill = UIKit.Image(UIKit.Rect("Fill", boss, 0f, 0f, new Vector2(4, 3), new Vector2(BossFillWidth, 10), new Vector2(0f, 0f)), new Color(1f, 0.35f, 0.45f));

        // Fader on top of everything.
        var f = UIKit.Stretch("Fader", transform);
        faderImage = UIKit.Image(f, Color.black);
        fader = f.gameObject.AddComponent<CanvasGroup>();
        fader.alpha = 1f;
        fader.blocksRaycasts = false;

        // Journey card (shown on black between rooms).
        var j = UIKit.Rect("Journey", transform, 0.5f, 0.5f, Vector2.zero, new Vector2(1600, 300));
        journeyGroup = j.gameObject.AddComponent<CanvasGroup>();
        journeyGroup.alpha = 0f;
        journeyLine = UIKit.Text(UIKit.Rect("Line", j, 0.5f, 1f, Vector2.zero, new Vector2(1500, 150), new Vector2(0.5f, 1f)), "", 44, TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.88f));
        journeyPlace = UIKit.Text(UIKit.Rect("Place", j, 0.5f, 0f, Vector2.zero, new Vector2(1500, 90), new Vector2(0.5f, 0f)), "", 36, TextAlignmentOptions.Center, new Color(1f, 0.78f, 0.45f));
        journeyPlace.fontStyle = FontStyles.Italic;

        musicA = gameObject.AddComponent<AudioSource>();
        musicB = gameObject.AddComponent<AudioSource>();
        // Music ignores the listener volume, so turning sound effects down (below) leaves it untouched.
        foreach (var m in new[] { musicA, musicB }) { m.loop = true; m.playOnAwake = false; m.volume = 0f; m.spatialBlend = 0f; m.ignoreListenerVolume = true; }
        AudioListener.volume = SfxVolume;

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

    /// <summary>What the player reads while travelling into each scene, so rooms join up as one journey.</summary>
    static readonly System.Collections.Generic.Dictionary<string, string[]> Journey = new System.Collections.Generic.Dictionary<string, string[]>
    {
        { "Home",   new[] { "It began on an ordinary night.", "The night she said \"five more minutes\"." } },
        { "Room01", new[] { "Clara steps through the tear after the Shadow.", "The trail leads forward in time. Year 2149." } },
        { "Room02", new[] { "The Shadow is always one step ahead. The portal drags her backwards.", "Sixty-six million years ago." } },
        { "Room03", new[] { "Every jump costs her a memory she doesn't notice losing.", "A courtyard outside of time. Closer to him now." } },
        { "Room04", new[] { "The last portal doesn't lead to a time at all.", "It leads to a memory." } },
        { "Ending", new[] { "She breaks the device. Time folds back on itself.", "To the night it all began." } },
    };

    /// <summary>Furthest room reached, for Continue on the title screen.</summary>
    public static int SavedProgress => PlayerPrefs.GetInt("ShrinkGrow.Progress", 0);
    public static bool ArrivedByPortal { get; private set; }

    IEnumerator LoadRoutine(string scene)
    {
        loading = true;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SetLetterbox(false);
        HideSubtitle();
        ShowBoss(null);
        string from = SceneManager.GetActiveScene().name;
        // Leaving a room cuts its music at once (the new room fades its own in). Two exceptions carry on:
        // the main theme from the title into Home, and the lullaby from the time rewind into the Ending.
        bool carryOn = scene == "Ending" || (from == "Title" && scene == "Home");
        if (!carryOn) StopMusicNow();
        bool travelling = from != scene && Journey.ContainsKey(scene) && scene != "Title";
        ArrivedByPortal = travelling && from != "Title" && scene != "Ending";

        if (travelling && from != "Title")
        {
            // Portal flash: white, then down to black.
            faderImage.color = new Color(0.85f, 0.95f, 1f);
            yield return Fade(1f, 0.35f);
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { faderImage.color = Color.Lerp(new Color(0.85f, 0.95f, 1f), Color.black, t / 0.6f); yield return null; }
            faderImage.color = Color.black;
        }
        else yield return Fade(1f, 0.8f);

        var op = SceneManager.LoadSceneAsync(scene);
        op.allowSceneActivation = false;
        if (travelling)
        {
            // Journey card while the next scene loads in the background.
            var lines = Journey[scene];
            journeyLine.text = lines[0];
            journeyPlace.text = lines[1];
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime * 1.5f) { journeyGroup.alpha = t; yield return null; }
            journeyGroup.alpha = 1f;
            float hold = 3.2f;
            while (hold > 0f && !(GameInput.Jump.WasPressedThisFrame() || GameInput.Interact.WasPressedThisFrame())) { hold -= Time.unscaledDeltaTime; yield return null; }
        }
        while (op.progress < 0.9f) yield return null;
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        yield return null;
        if (travelling)
        {
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime * 2f) { journeyGroup.alpha = t; yield return null; }
            journeyGroup.alpha = 0f;
        }
        int index = System.Array.IndexOf(Flow, scene);
        // Save the room you are in now (not the furthest ever), so Continue resumes here.
        if (index >= 1 && index < Flow.Length - 1) { PlayerPrefs.SetInt("ShrinkGrow.Progress", index); PlayerPrefs.Save(); }
        if (scene == "Ending") { PlayerPrefs.SetInt("ShrinkGrow.Progress", 0); PlayerPrefs.Save(); }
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
    /// <summary>Silence both music sources immediately (no fade).</summary>
    public void StopMusicNow()
    {
        StopCoroutine(nameof(Crossfade));
        foreach (var m in new[] { musicA, musicB }) { if (!m) continue; m.Stop(); m.volume = 0f; m.clip = null; }
        fading = null;
    }

    Coroutine fading;

    public void PlayMusic(AudioClip clip, float volume = 0.55f, float fade = 2f, bool loop = true)
    {
        var current = aIsActive ? musicA : musicB;
        if (clip != null && current.clip == clip && current.isPlaying) return;
        var next = aIsActive ? musicB : musicA;
        aIsActive = !aIsActive;
        next.clip = clip;
        next.loop = loop; // false: play it through once, then silence
        if (clip) next.Play();
        if (fading != null) StopCoroutine(fading);
        fading = StartCoroutine(Crossfade(current, next, volume, fade));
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
    const float BossFillWidth = 512f;
    public void ShowBoss(string name, float health01 = 1f)
    {
        if (bossGroup == null) return;
        bossGroup.alpha = string.IsNullOrEmpty(name) ? 0f : 1f;
        if (!string.IsNullOrEmpty(name)) bossName.text = name;
        var rt = bossFill.rectTransform;
        rt.sizeDelta = new Vector2(BossFillWidth * Mathf.Clamp01(health01), rt.sizeDelta.y);
    }
}
