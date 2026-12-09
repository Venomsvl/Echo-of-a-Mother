using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Lightweight cutscene: a list of beats, each with an optional camera shot (position + look target,
/// with a slow push-in), a subtitle line and a sound. Locks the player, adds letterbox bars, and lets
/// the player advance with Jump / Submit. Used for every story moment in the game.
/// </summary>
public class StorySequence : MonoBehaviour
{
    [Serializable]
    public class Beat
    {
        public string speaker;
        [TextArea] public string text;
        public float seconds = 3.5f;
        public Transform shot;        // camera position/rotation; null keeps the current view
        public Transform lookAt;      // optional, overrides shot rotation
        public float pushIn = 0.6f;   // metres the camera drifts forward during the beat
        public AudioClip sound;
        public UnityEvent onBeat = new UnityEvent();
    }

    public Beat[] beats = new Beat[0];
    public bool playOnStart;
    public bool letterbox = true;
    public bool fadeOutAtEnd;
    public UnityEvent onFinished = new UnityEvent();

    public bool Playing { get; private set; }
    static int playingCount;
    /// <summary>True while any cutscene is running (the HUD hides itself).</summary>
    public static bool AnyPlaying => playingCount > 0;
    void OnDisable() { if (Playing) { Playing = false; playingCount = Mathf.Max(0, playingCount - 1); } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetCount() => playingCount = 0;
    public bool Finished { get; private set; }

    void Start() { if (playOnStart) Play(); }

    public Coroutine Play() => StartCoroutine(Run());

    IEnumerator Run()
    {
        Playing = true;
        playingCount++;
        var player = FindAnyObjectByType<PlayerController>();
        var size = player ? player.GetComponent<SizeDevice>() : null;
        var cam = Camera.main;
        var follow = cam ? cam.GetComponent<ThirdPersonCamera>() : null;
        if (player) player.InputLocked = true;
        if (size) size.Locked = true;
        if (letterbox) Game.I.SetLetterbox(true);
        var audio = GetComponent<AudioSource>(); if (!audio) audio = gameObject.AddComponent<AudioSource>();
        audio.spatialBlend = 0f;

        foreach (var b in beats)
        {
            b.onBeat?.Invoke();
            if (b.sound) audio.PlayOneShot(b.sound);
            if (!string.IsNullOrEmpty(b.text)) Game.I.ShowSubtitle(b.speaker, b.text); else Game.I.HideSubtitle();

            Vector3 startPos = cam ? cam.transform.position : Vector3.zero;
            Quaternion startRot = cam ? cam.transform.rotation : Quaternion.identity;
            bool hasShot = b.shot && cam;
            if (hasShot && follow) follow.enabled = false;

            float minTime = 0.4f;
            for (float t = 0; t < b.seconds; t += Time.deltaTime)
            {
                if (hasShot)
                {
                    float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.9f));
                    Vector3 target = b.shot.position + b.shot.forward * (b.pushIn * t / b.seconds);
                    Quaternion rot = b.lookAt ? Quaternion.LookRotation(b.lookAt.position - target) : b.shot.rotation;
                    // First beat with a shot cuts; later ones glide from the previous framing.
                    cam.transform.SetPositionAndRotation(Vector3.Lerp(startPos, target, blend), Quaternion.Slerp(startRot, rot, blend));
                }
                if (t > minTime && (GameInput.Jump.WasPressedThisFrame() || GameInput.Interact.WasPressedThisFrame())) break;
                yield return null;
            }
        }

        Game.I.HideSubtitle();
        if (fadeOutAtEnd) yield return Game.I.Fade(1f, 0.8f);
        if (letterbox) Game.I.SetLetterbox(false);
        if (follow) { follow.enabled = true; follow.SnapBehindTarget(); }
        if (player) player.InputLocked = false;
        if (size) size.Locked = false;
        if (Playing) playingCount = Mathf.Max(0, playingCount - 1);
        Playing = false;
        Finished = true;
        onFinished?.Invoke();
        if (fadeOutAtEnd) yield return Game.I.Fade(0f, 0.8f);
    }
}
