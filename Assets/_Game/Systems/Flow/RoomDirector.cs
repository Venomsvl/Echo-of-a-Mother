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
    public UnityEvent onRoomComplete = new UnityEvent();

    IEnumerator Start()
    {
        yield return null;
        if (music) Game.I.PlayMusic(music, musicVolume);
        if (exit) exit.gameObject.SetActive(false);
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
            string hint = i < objectiveHints.Length ? objectiveHints[i] : null;
            if (!string.IsNullOrEmpty(hint)) GameHUD.Hint(Format(hint), 7f);
            float nag = 0;
            while (!o.Done)
            {
                nag += Time.deltaTime;
                if (nag > 40f && !string.IsNullOrEmpty(hint)) { GameHUD.Hint(Format(hint), 6f); nag = 0; }
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
        }

        if (music) Game.I.PlayMusic(music, musicVolume);
        if (outro) yield return outro.Play();
        onRoomComplete?.Invoke();
        if (exit)
        {
            exit.gameObject.SetActive(true);
            GameHUD.Hint("A way forward has opened.", 5f);
        }
        else if (autoAdvance) Game.I.Next();
    }

    /// <summary>Replaces {Shrink}, {Grow}, {Jump}, {Interact} with the current device's button names.</summary>
    public static string Format(string s)
    {
        foreach (GameAction a in System.Enum.GetValues(typeof(GameAction)))
            s = s.Replace("{" + a + "}", ButtonPrompts.For(a));
        return s;
    }
}
