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
    }

    void Update()
    {
        if (!Locked && !IsChanging)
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
        if (target > Size && !HasRoomFor(ScaleOf(target)))
        {
            Play(bonkSound, 1f);
            GrowBlocked?.Invoke();
            return false;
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

    bool HasRoomFor(float scale)
    {
        float r = baseRadius * scale * 0.95f;
        float h = baseHeight * scale;
        Vector3 bottom = transform.position + Vector3.up * (r + 0.05f);
        Vector3 top = transform.position + Vector3.up * Mathf.Max(r + 0.05f, h - r);
        int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        return !Physics.CheckCapsule(bottom, top, r, mask, QueryTriggerInteraction.Ignore);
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
