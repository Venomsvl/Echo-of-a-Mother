using System;
using System.Collections;
using UnityEngine;

public enum PlayerSize { Small = 0, Normal = 1, Big = 2 }

/// <summary>
/// Clara's size device (GDD core mechanic).
/// Q / LB / L1 shrinks one step, E / RB / R1 grows one step. Each change costs 1 energy cell (5 max),
/// cells refill slowly, and squashing a Tiny as Big gives one back instantly (AddCell).
/// Growing is blocked when there is no room: bonk sound, red flash, small shake.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class SizeDevice : MonoBehaviour
{
    [Header("Scales (GDD: Small 0.3, Normal 1.0, Big 2.5)")]
    public float smallScale = 0.3f;
    public float normalScale = 1f;
    public float bigScale = 2.5f;

    [Header("Energy")]
    public int maxCells = 5;
    public float refillSeconds = 6f;
    public bool infiniteEnergy;

    [Header("Feel")]
    public float tweenSeconds = 0.25f;
    public float overshoot = 1.7f;

    [Header("Sounds")]
    public AudioClip shrinkSound;
    public AudioClip growSound;
    public AudioClip bonkSound;
    public AudioClip noEnergySound;

    public PlayerSize Size { get; private set; } = PlayerSize.Normal;
    public float CurrentScale => transform.localScale.y;
    public int Cells { get; private set; }
    public float RefillProgress { get; private set; }
    public bool IsChanging { get; private set; }

    /// <summary>Raised after a size change starts (old, new).</summary>
    public event Action<PlayerSize, PlayerSize> SizeChanged;
    public event Action GrowBlocked;
    public event Action EnergyChanged;

    /// <summary>Set by tools or cutscenes to lock the device.</summary>
    public bool Locked { get; set; }

    /// <summary>Does Clara have the device yet? (Home: not until she picks it up off her workbench.)</summary>
    public static bool Equipped = true;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetEquipped() => Equipped = true;
    GameObject cuff;

    CharacterController cc;
    AudioSource audioSource;
    float baseHeight, baseRadius;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        baseHeight = cc.height;
        baseRadius = cc.radius;
        Cells = maxCells;
    }

    void Start()
    {
        // Every gameplay scene gets the HUD automatically when the player is present.
        if (FindAnyObjectByType<GameHUD>() == null)
            new GameObject("GameHUD").AddComponent<GameHUD>().device = this;
        BuildCuff();
    }

    /// <summary>The device, worn on her left wrist: a metal cuff with a glowing core.</summary>
    void BuildCuff()
    {
        var anim = GetComponentInChildren<Animator>();
        var arm = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftLowerArm) : null;
        var hand = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftHand) : null;
        if (!arm || !hand) return;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var metal = new Material(lit); metal.SetColor("_BaseColor", new Color(0.75f, 0.78f, 0.85f)); metal.SetFloat("_Metallic", 0.8f); metal.SetFloat("_Smoothness", 0.8f);
        var glow = new Material(lit); glow.SetColor("_BaseColor", Color.black); glow.EnableKeyword("_EMISSION"); glow.SetColor("_EmissionColor", new Color(0.3f, 0.9f, 1f) * 4f);
        cuff = new GameObject("WristDevice");
        cuff.transform.SetParent(arm, false);
        var along = hand.position - arm.position;
        float len = along.magnitude;
        cuff.transform.position = Vector3.Lerp(arm.position, hand.position, 0.78f);
        cuff.transform.rotation = Quaternion.FromToRotation(Vector3.up, along.normalized);
        var inv = 1f / Mathf.Max(0.001f, arm.lossyScale.x);
        var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(band.GetComponent<Collider>());
        band.transform.SetParent(cuff.transform, false);
        band.transform.localScale = new Vector3(len * 0.32f, len * 0.11f, len * 0.32f) * inv;
        band.GetComponent<Renderer>().sharedMaterial = metal;
        var core = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(core.GetComponent<Collider>());
        core.transform.SetParent(cuff.transform, false);
        core.transform.localPosition = new Vector3(0f, 0f, len * 0.15f) * inv;
        core.transform.localScale = Vector3.one * len * 0.12f * inv;
        core.GetComponent<Renderer>().sharedMaterial = glow;
        foreach (var r in cuff.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.gameObject.layer = gameObject.layer; }
        cuff.SetActive(Equipped);
    }

    void Update()
    {
        if (cuff && cuff.activeSelf != Equipped) cuff.SetActive(Equipped);
        if (!Equipped)
        {
            if (GameInput.Shrink.WasPressedThisFrame() || GameInput.Grow.WasPressedThisFrame()) GameHUD.Hint("You don't have the size device yet. It's on your workbench.", 2.5f);
        }
        else if (!Locked && !IsChanging)
        {
            if (GameInput.Shrink.WasPressedThisFrame()) Request(Size - 1);
            else if (GameInput.Grow.WasPressedThisFrame()) Request(Size + 1);
        }

        if (Cells < maxCells)
        {
            RefillProgress += Time.deltaTime / refillSeconds;
            if (RefillProgress >= 1f) { RefillProgress = 0f; Cells++; EnergyChanged?.Invoke(); }
        }
        else RefillProgress = 0f;
    }

    public float ScaleOf(PlayerSize s) => s == PlayerSize.Small ? smallScale : s == PlayerSize.Big ? bigScale : normalScale;

    /// <summary>Try to change to the given size. Returns false if blocked or out of energy.</summary>
    public bool Request(PlayerSize target)
    {
        if (target < PlayerSize.Small || target > PlayerSize.Big || target == Size) return false;
        if (!infiniteEnergy && Cells <= 0) { Play(noEnergySound, 1f); return false; }
        if (target > Size && !HasRoomFor(ScaleOf(target), transform.position))
        {
            // Small Clara often stands right against a wall or under a shelf. Rather than refusing,
            // step her to the nearest clear spot (if there is one close by) and grow there.
            if (FindRoom(ScaleOf(target), out var spot)) MoveTo(spot);
            else
            {
                Play(bonkSound, 1f);
                GrowBlocked?.Invoke();
                GameHUD.Hint("No room to grow here. Step out into the open first.", 3f);
                return false;
            }
        }

        if (!infiniteEnergy) { Cells--; EnergyChanged?.Invoke(); }
        var old = Size;
        Size = target;
        StartCoroutine(Tween(ScaleOf(old), ScaleOf(target)));
        Play(target > old ? growSound : shrinkSound, target > old ? 0.9f + 0.1f * (int)target : 1f);
        if (target > old) Rumble.Grow();
        SizeChanged?.Invoke(old, target);
        return true;
    }

    /// <summary>Instant size set with no cost or feedback (checkpoints, cutscenes).</summary>
    public void ForceSize(PlayerSize s)
    {
        StopAllCoroutines();
        IsChanging = false;
        var old = Size;
        Size = s;
        transform.localScale = Vector3.one * ScaleOf(s);
        if (old != s) SizeChanged?.Invoke(old, s);
    }

    public void AddCell()
    {
        if (Cells >= maxCells) return;
        Cells++;
        EnergyChanged?.Invoke();
    }

    /// <summary>Removes a cell (a Tiny stealing from Clara's belt).</summary>
    public bool StealCell()
    {
        if (Cells <= 0) return false;
        Cells--;
        EnergyChanged?.Invoke();
        return true;
    }

    bool HasRoomFor(float scale, Vector3 feet)
    {
        float r = baseRadius * scale * 0.85f;
        float h = baseHeight * scale * 0.95f;
        Vector3 bottom = feet + Vector3.up * (r + 0.08f);
        Vector3 top = feet + Vector3.up * Mathf.Max(r + 0.08f, h - r);
        int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        return !Physics.CheckCapsule(bottom, top, r, mask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Searches rings around Clara for floor with enough room for the given scale.</summary>
    bool FindRoom(float scale, out Vector3 spot)
    {
        int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        var here = transform.position;
        for (float d = 0.35f; d <= 1.8f; d += 0.35f)
            for (int i = 0; i < 16; i++)
            {
                var dir = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                var probe = here + dir * d;
                // Must be reachable in a straight line at the current size, and have floor under it.
                if (Physics.Linecast(here + Vector3.up * 0.15f, probe + Vector3.up * 0.15f, mask, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(probe + Vector3.up * 0.5f, Vector3.down, out var hit, 1.2f, mask, QueryTriggerInteraction.Ignore)) continue;
                if (HasRoomFor(scale, hit.point)) { spot = hit.point; return true; }
            }
        spot = here;
        return false;
    }

    void MoveTo(Vector3 feet)
    {
        bool was = cc.enabled;
        cc.enabled = false;
        transform.position = feet + Vector3.up * 0.02f;
        cc.enabled = was;
    }

    IEnumerator Tween(float from, float to)
    {
        IsChanging = true;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / tweenSeconds;
            float e = EaseOutBack(Mathf.Clamp01(t), overshoot);
            // Squash and stretch: wider and shorter at the start, taller at the overshoot.
            float s = Mathf.LerpUnclamped(from, to, e);
            float stretch = 1f + Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.12f * Mathf.Sign(to - from);
            transform.localScale = new Vector3(s / Mathf.Sqrt(stretch), s * stretch, s / Mathf.Sqrt(stretch));
            yield return null;
        }
        transform.localScale = Vector3.one * to;
        IsChanging = false;
    }

    static float EaseOutBack(float x, float c1)
    {
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    void Play(AudioClip clip, float pitch)
    {
        if (clip == null) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip);
    }
}
