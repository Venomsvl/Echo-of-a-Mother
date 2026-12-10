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
        public Transform subject;     // optional: frame this character live (with Clara if she speaks)
        public float bringWithin;     // optional: move the subject to this distance in front of Clara first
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
    static int ViewMask => ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");

    static Bounds BoundsOf(Transform t)
    {
        // Characters: measure from the skeleton (a skinned mesh that was just switched on can report stale bounds).
        var an = t.GetComponentInChildren<Animator>();
        if (an && an.isHuman)
        {
            var head = an.GetBoneTransform(HumanBodyBones.Head);
            if (head)
            {
                float top = head.position.y + 0.15f * t.lossyScale.y, bottom = t.position.y;
                var c = new Vector3(head.position.x, (top + bottom) * 0.5f, head.position.z);
                return new Bounds(c, new Vector3(0.6f * t.lossyScale.y, Mathf.Max(0.1f, top - bottom), 0.6f * t.lossyScale.y));
            }
        }
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(t.position + Vector3.up * 0.5f, Vector3.one);
        var b = rs[0].bounds; foreach (var r in rs) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
        return b;
    }

    /// <summary>First direction (of several around <paramref name="fwd"/>) with a clear view of <paramref name="look"/>.</summary>
    static Vector3 Clear(Vector3 look, Vector3 fwd, float want, float radius, float[] yaws)
    {
        Vector3 best = look + fwd * want; float bestD = -1f;
        foreach (var yaw in yaws)
        {
            var dir = (Quaternion.Euler(0, yaw, 0) * fwd + Vector3.up * 0.08f).normalized;
            float d = want;
            if (Physics.SphereCast(look, radius, dir, out var hit, want, ViewMask, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0f, hit.distance - radius);
            if (d >= want * 0.95f) return look + dir * d;
            if (d > bestD) { bestD = d; best = look + dir * Mathf.Max(d, want * 0.35f); }
        }
        return best;
    }

    /// <summary>A shot of any character, sized to how big they are (works for a tiny thief or a giant).</summary>
    static void FrameSubject(Transform subj, Transform clara, out Vector3 camPos, out Vector3 look)
    {
        var b = BoundsOf(subj);
        float h = Mathf.Max(0.15f, b.size.y);
        look = b.center + Vector3.up * h * 0.18f;
        var fwd = subj.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
        // Something big (a boss) is seen from Clara's side, the way she sees it: that path is open.
        if (h > 2f && clara) { var tc = clara.position - b.center; tc.y = 0; if (tc.sqrMagnitude > 0.01f) fwd = tc.normalized; }
        camPos = Clear(look, fwd, Mathf.Max(0.8f, h * 2.6f), Mathf.Max(0.05f, h * 0.08f), new[] { 25f, -25f, 50f, -50f, 0f, 90f, -90f });
        // Never from under the floor: keep the camera a little above whatever ground is beneath it.
        if (Physics.Raycast(camPos + Vector3.up * 3f, Vector3.down, out var g, 6f, ViewMask, QueryTriggerInteraction.Ignore) && camPos.y < g.point.y + 0.6f)
            camPos.y = g.point.y + 0.6f;
        if (look.y < b.min.y + 0.2f) look.y = b.min.y + 0.2f;
    }

    /// <summary>Clara and who she's talking to, both in frame, seen from the side of the line between them.</summary>
    static void TwoShot(Transform clara, Transform subj, out Vector3 camPos, out Vector3 look)
    {
        float sc = clara.lossyScale.y;
        var anim = clara.GetComponentInChildren<Animator>();
        var head = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
        var a = head ? head.position : clara.position + Vector3.up * 1.55f * sc;
        var sb = BoundsOf(subj);
        var bpt = sb.center + Vector3.up * sb.size.y * 0.2f;
        var line = bpt - a; line.y = 0;
        float sep = line.magnitude;
        var dir = sep > 0.01f ? line / sep : clara.forward;
        look = Vector3.Lerp(a, bpt, 0.5f);
        var side = Vector3.Cross(Vector3.up, dir);
        float want = Mathf.Clamp(sep * 0.9f + 1.4f * sc, 1.2f * sc, 9f);
        // Side-on first (both faces in profile), then over Clara's shoulder, then the reverse.
        camPos = Clear(look, (side - dir * 0.35f).normalized, want, 0.12f * sc, new[] { 0f, 180f, 20f, 160f, -20f, 200f });
    }

    /// <summary>Puts a character a few metres in front of Clara (on the ground, in plain view) for a face-to-face beat.</summary>
    static void Bring(Transform subj, Transform clara, float dist)
    {
        var to = subj.position - clara.position; to.y = 0;
        if (to.magnitude <= dist + 1f) { FaceEachOther(subj, clara); return; }
        var dir = to.normalized;
        var origin = clara.position + Vector3.up * 0.5f;
        float d = dist;
        if (Physics.Raycast(origin, dir, out var hit, dist + 0.3f, ViewMask, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0.8f, hit.distance - 0.4f);
        var p = clara.position + dir * d;
        if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var g, 3f, ViewMask, QueryTriggerInteraction.Ignore)) p.y = g.point.y;
        subj.position = p;
        FaceEachOther(subj, clara);
    }

    static void FaceEachOther(Transform subj, Transform clara)
    {
        var d = clara.position - subj.position; d.y = 0;
        if (d.sqrMagnitude > 0.01f) { subj.rotation = Quaternion.LookRotation(d); clara.rotation = Quaternion.LookRotation(-d); }
    }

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

        float baseNear = cam ? cam.nearClipPlane : 0.1f;
        foreach (var b in beats)
        {
            b.onBeat?.Invoke();
            if (b.sound) audio.PlayOneShot(b.sound);
            if (!string.IsNullOrEmpty(b.text)) Game.I.ShowSubtitle(b.speaker, b.text); else Game.I.HideSubtitle();

            Vector3 startPos = cam ? cam.transform.position : Vector3.zero;
            Quaternion startRot = cam ? cam.transform.rotation : Quaternion.identity;
            // Shots of Clara are framed live on wherever she really is (a fixed spot placed at the
            // room start would aim at empty floor, or at her chest, once she has moved).
            bool live = cam && player && (b.subject || b.speaker == "Clara" || (b.shot && b.shot.name.Contains("Clara")));
            Vector3 livePos = default, liveLook = default;
            if (live && b.subject && b.bringWithin > 0f) Bring(b.subject, player.transform, b.bringWithin);
            if (live && b.subject && b.speaker == "Clara") TwoShot(player.transform, b.subject, out livePos, out liveLook);
            else if (live && b.subject) FrameSubject(b.subject, player.transform, out livePos, out liveLook);
            else if (live) FrameClara(player.transform, out livePos, out liveLook);
            bool hasShot = (b.shot || live) && cam;
            if (hasShot && follow) follow.enabled = false;
            // A subject that moves during the beat (the Shadow walking off) is kept in frame by turning to follow it.
            Vector3 subj0 = live && b.subject ? BoundsOf(b.subject).center : default;
            // Leaves and pickups have no colliders to dodge, so clip anything right at the lens.
            if (hasShot) cam.nearClipPlane = live ? Mathf.Clamp(Vector3.Distance(livePos, liveLook) * 0.3f, 0.05f, 2.5f) : baseNear;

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
                        var lk = liveLook;
                        if (b.subject && b.subject.gameObject.activeInHierarchy) lk += BoundsOf(b.subject).center - subj0;
                        rot = Quaternion.LookRotation(lk - target);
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
        if (cam) cam.nearClipPlane = baseNear;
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
