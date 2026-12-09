using UnityEngine;

/// <summary>Starts a scene's music through the Game singleton (for scenes without a RoomDirector).</summary>
public class EndingMusic : MonoBehaviour
{
    public AudioClip clip;
    [Range(0, 1)] public float volume = 0.5f;
    void Start() { if (clip && Game.I) Game.I.PlayMusic(clip, volume, 3f); }
}
