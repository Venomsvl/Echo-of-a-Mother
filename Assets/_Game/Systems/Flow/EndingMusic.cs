using UnityEngine;

/// <summary>Starts a piece of music through the Game singleton: on Start (scenes without a RoomDirector,
/// like the Ending), or on cue from a story beat (Play), e.g. the lullaby as Clara rewinds time.</summary>
public class EndingMusic : MonoBehaviour
{
    public AudioClip clip;
    [Range(0, 1)] public float volume = 0.5f;
    public bool playOnStart = true;
    public float fade = 3f;

    void Start() { if (playOnStart) Play(); }

    public void Play() { if (clip && Game.I) Game.I.PlayMusic(clip, volume, fade); }
}