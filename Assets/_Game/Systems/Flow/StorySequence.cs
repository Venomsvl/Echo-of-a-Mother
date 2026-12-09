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

    /// <summary>
    /// A medium close-up of Clara: in front of her and a little to the side, at eye level, looking at
    /// her face. Tries a few angles and keeps the first one with a clear line of sight (no walls).
    /// </summary>
    static void FrameClara(Transform clara, out Vector3 camPos, out Vector3 look)
    {
        float sc = clara.lossyScale.y;
        var anim = clara.GetComponentInChildren<Animator>();
        var head = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
        var eyes = head ? head.position + Vector3.up * 0.06f * sc : clara.position + Vector3.up * 1.58f * sc;
        look = eyes - Vector3.up * 0.12f * sc; // between face and shoulders
        int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        float want = 1.9f * sc;
        camPos = eyes + clara.forward * want;
        float best = -1f;
        foreach (var yaw in new[] { 28f, -28f, 55f, -55f, 0f, 150f, -150f })
        {
            var dir = Quaternion.Euler(0, yaw, 0) * clara.forward;
            dir = (dir + Vector3.up * 0.06f).normalized;
            float d = want;
            if (Physics.SphereCast(eyes, 0.12f * sc, dir, out var hit, want, mask, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0f, hit.distance - 0.08f * sc);
            if (d >= want * 0.95f) { camPos = eyes + dir * d; return; }
            if (d > best) { best = d; camPos = eyes + dir * Mathf.Max(d, 0.5f * sc); }
        }
    }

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
            // Shots of Clara are framed live on wherever she really is (a fixed spot placed at the
            // room start would aim at empty floor, or at her chest, once she has moved).
            bool live = cam && player && (b.speaker == "Clara" || (b.shot && b.shot.name.Contains("Clara")));
            Vector3 livePos = default, liveLook = default;
            if (live) FrameClara(player.transform, out livePos, out liveLook);
            bool hasShot = (b.shot || live) && cam;
            if (hasShot && follow) follow.enabled = false;

            float minTime = 0.4f;
            for (float t = 0; t < b.seconds; t += Time.deltaTime)
            {
                if (hasShot)
                {
                    float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.9f));
                    Vector3 target; Quaternion rot;
                    if (live)
                    {
                        float sc = player.transform.lossyScale.y;
                        target = livePos + (liveLook - livePos).normalized * (0.25f * sc * t / b.seconds);
                        rot = Quaternion.LookRotation(liveLook - target);
                    }
                    else
                    {
                        target = b.shot.position + b.shot.forward * (b.pushIn * t / b.seconds);
                        rot = b.lookAt ? Quaternion.LookRotation(b.lookAt.position - target) : b.shot.rotation;
                    }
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
