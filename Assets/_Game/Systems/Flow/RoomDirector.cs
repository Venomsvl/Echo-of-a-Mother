using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Runs one room: music, title card, intro cutscene, objectives (shown as hints), outro cutscene,
/// reward and the exit portal that leads to the next room.
/// </summary>
public class RoomDirector : MonoBehaviour
{
    public string roomTitle = "Room";
    public string roomSubtitle = "";
    public AudioClip music;
    [Range(0, 1)] public float musicVolume = 0.5f;
    public StorySequence intro;
    public Objective[] objectives = new Objective[0];
    [TextArea] public string[] objectiveHints = new string[0];
    public StorySequence[] objectiveIntros = new StorySequence[0];
    public AudioClip[] objectiveMusic = new AudioClip[0];
    public StorySequence outro;
    public ExitPortal exit;
    public bool autoAdvance;          // for rooms that end on a cutscene instead of a portal
    [Header("Arrival & exit (joins the rooms into one journey)")]
    public GameObject arrivalEffect;  // portal burst Clara falls out of
    public AudioClip arrivalSound;
    public ShadowGlimpse shadowGlimpse;
    [TextArea] public string exitHint = "A way forward has opened.";
    [Header("Tools (one earned per room, needed in the next)")]
    public Tool toolsAtStart;         // what Clara already carries when this room starts
    public Tool rewardTool;           // what she earns when it's cleared
    public bool resetTools;           // the start of a new run (Home)
    public bool deviceAtStart = true; // Home: false until she picks it up
    public ToolPickup reward;         // the object she picks up at the end (shows the tool/keepsake in the world)
    public int rewardAfterObjective = -1; // play the outro and hand out the reward after this objective (more objectives follow)
    public bool autoCrawl = true;
    public UnityEvent onRoomComplete = new UnityEvent();

    /// <summary>Where the objective marker should point right now (null = nothing to show).</summary>
    public static Vector3? MarkerTarget
    {
        get
        {
            if (!active) return null;
            if (active.current && !active.current.Done) return active.current.MarkerPosition;
            if (active.reward && active.reward.Showing) return active.reward.transform.position;
            if (active.exit && active.exit.gameObject.activeInHierarchy) return active.exit.transform.position;
            return null;
        }
    }
    static RoomDirector active;
    Objective current;
    void OnEnable() => active = this;
    void OnDisable() { if (active == this) active = null; }

    IEnumerator Start()
    {
        if (music) Game.I.PlayMusic(music, musicVolume, 6f); // starts right away, rises gently
        yield return null;
        if (exit) exit.gameObject.SetActive(false);
        SizeDevice.Equipped = deviceAtStart;
        PlayerController.AutoCrawl = autoCrawl;
        if (resetTools) ToolBelt.ResetTools();
        ToolBelt.Own(toolsAtStart);
        Arrive();
        StartCoroutine(Game.I.TitleCard(roomTitle, roomSubtitle));
        yield return new WaitForSeconds(1.2f);
        if (intro) yield return intro.Play();

        for (int i = 0; i < objectives.Length; i++)
        {
            var o = objectives[i];
            if (o == null) continue;
            if (i < objectiveIntros.Length && objectiveIntros[i]) yield return objectiveIntros[i].Play();
            if (i < objectiveMusic.Length && objectiveMusic[i]) Game.I.PlayMusic(objectiveMusic[i], musicVolume);
            o.BeginObjective();
            current = o;
            if (PlayerHealth.I) PlayerHealth.I.SetCheckpoint(PlayerHealth.I.transform.position, PlayerHealth.I.transform.rotation);
            string hint = i < objectiveHints.Length ? objectiveHints[i] : null;
            if (!string.IsNullOrEmpty(hint)) GameHUD.Hint(Format(hint), 7f);
            float nag = 0;
            while (!o.Done)
            {
                nag += Time.deltaTime;
                if (nag > 40f && !string.IsNullOrEmpty(hint)) { GameHUD.Hint(Format(hint), 6f); nag = 0; }
                yield return null;
            }
            current = null;
            yield return new WaitForSeconds(0.6f);
            if (i == rewardAfterObjective) yield return OutroAndReward();
        }

        if (!rewarded) yield return OutroAndReward();
        onRoomComplete?.Invoke();
        if (exit)
        {
            exit.gameObject.SetActive(true);
            if (shadowGlimpse) shadowGlimpse.Play();
            GameHUD.Hint(Format(exitHint), 7f);
        }
        else if (autoAdvance) Game.I.Next();
    }

    bool rewarded;
    IEnumerator OutroAndReward()
    {
        rewarded = true;
        if (music) Game.I.PlayMusic(music, musicVolume);
        if (outro) yield return outro.Play();
        if (reward)
        {
            reward.Appear();
            GameHUD.Hint(Format(reward.findHint), 6f);
            while (!reward.PickedUp) yield return null;
            yield return new WaitForSeconds(reward.tool != Tool.None ? 6f : 1f);
        }
        else if (rewardTool != Tool.None) ToolBelt.Grant(rewardTool);
    }

    /// <summary>Clara tumbles out of a portal where the last room's portal dropped her.</summary>
    void Arrive()
    {
        var player = FindAnyObjectByType<PlayerController>();
        if (!player || !arrivalEffect) return;
        var p = player.transform.position;
        var fx = Instantiate(arrivalEffect, p + Vector3.up * 1.3f, Quaternion.LookRotation(player.transform.forward));
        fx.transform.localScale *= 1.6f;
        Destroy(fx, 4f);
        if (arrivalSound) AudioSource.PlayClipAtPoint(arrivalSound, p, 0.9f);
        player.Teleport(p + Vector3.up * 0.8f, player.transform.rotation);
        CameraShake.Add(0.25f);
    }

    /// <summary>Replaces {Shrink}, {Grow}, {Jump}, {Interact} with the current device's button names.</summary>
    public static string Format(string s)
    {
        foreach (GameAction a in System.Enum.GetValues(typeof(GameAction)))
            s = s.Replace("{" + a + "}", ButtonPrompts.For(a));
        return s;
    }
}
