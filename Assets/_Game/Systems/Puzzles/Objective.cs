using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;


/// <summary>Anything the room waits for. Call Complete() once.</summary>
public abstract class Objective : MonoBehaviour
{
    public UnityEvent onCompleted = new UnityEvent();
    public UnityEvent onBegin = new UnityEvent();

    /// <summary>Called by the RoomDirector when this becomes the current objective.</summary>
    public virtual void BeginObjective() { onBegin?.Invoke(); }
    public bool Done { get; private set; }
    /// <summary>Where the HUD objective marker points while this is the current objective.</summary>
    public virtual Vector3 MarkerPosition => transform.position;
    public event Action<Objective> Completed;

    protected void Complete()
    {
        if (Done) return;
        Done = true;
        Completed?.Invoke(this);
        onCompleted?.Invoke();
    }

    protected static PlayerController Player => cached ? cached : cached = FindAnyObjectByType<PlayerController>();
    static PlayerController cached;
    protected static SizeDevice PlayerSize => Player ? Player.GetComponent<SizeDevice>() : null;

    protected static AudioSource OneShot(Vector3 at, AudioClip clip, float volume = 1f)
    {
        if (!clip) return null;
        var go = new GameObject("SFX");
        go.transform.position = at;
        var a = go.AddComponent<AudioSource>();
        a.clip = clip; a.volume = volume; a.spatialBlend = 0.6f; a.minDistance = 4f; a.Play();
        Destroy(go, clip.length + 0.1f);
        return a;
    }
}

