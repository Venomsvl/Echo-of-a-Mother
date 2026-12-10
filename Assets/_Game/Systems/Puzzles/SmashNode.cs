using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Weak point smashed by landing on (or slamming into) it while Big. Bosses are built from these.
/// </summary>
public class SmashNode : Objective
{
    public float radius = 2.2f;
    public float minFallSpeed = 3f;
    public GameObject visual;
    public GameObject breakEffect;
    public AudioClip smashSound;
    public bool bigOnly = true;
    public float bobAmount = 0.15f;
    public bool spinVisual = true;   // the floating-crystal look; props (pylons, trees, towers) stay put
    public bool topple;              // on smash the prop falls over instead of vanishing
    public Vector3 toppleToward;     // world point it falls toward (e.g. the boss)
    public GameObject idleGlow;      // switched off when it's smashed
    public float holdToSmash;        // > 0: hold Interact this long next to it (any size); the searchlight interrupts
    float holdProgress;

    Vector3 home;
    bool subscribed;
    float hintCooldown;

    static readonly System.Collections.Generic.List<SmashNode> all = new System.Collections.Generic.List<SmashNode>();
    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    /// <summary>Only the closest unbroken overload node responds, so one hold never breaks two.</summary>
    bool IsNearestHoldNode(float myDist)
    {
        foreach (var n in all)
            if (n != this && n && !n.Done && n.holdToSmash > 0f && Vector3.Distance(Player.transform.position, n.transform.position) < myDist) return false;
        return true;
    }

    void Start() { home = transform.position; }

    void Update()
    {
        if (!subscribed && Player) { Player.Landed += OnLanded; subscribed = true; }
        // Up close, Clara can overload it with the device instead of jumping on it.
        if (!Done && Player)
        {
            float d = Vector3.Distance(Player.transform.position, transform.position);
            float reach = radius * (PlayerSize ? Mathf.Max(1f, PlayerSize.CurrentScale * 0.6f) : 1f);
            if (d < reach && !Player.InputLocked && (holdToSmash <= 0f || IsNearestHoldNode(d)))
            {
                bool isBig = PlayerSize && PlayerSize.Size == global::PlayerSize.Big;
                hintCooldown -= Time.deltaTime;
                bool isSmall = PlayerSize && PlayerSize.Size == global::PlayerSize.Small;
                if (holdToSmash > 0f && isSmall)
                {
                    holdProgress = 0f;
                    if (hintCooldown <= 0f) { GameHUD.Hint(RoomDirector.Format("Too small to reach the pylon's panel. Grow back with {Grow}, then hold {Interact}."), 2f); hintCooldown = 2.2f; }
                }
                else if (holdToSmash > 0f)
                {
                    if (Time.time - Boss.LastSpottedTime < 0.15f)
                    {
                        if (holdProgress > 0f) GameHUD.Hint("Spotted! The overload was interrupted.", 1.5f);
                        else if (GameInput.Interact.WasPressedThisFrame() || (hintCooldown <= 0f && GameInput.Interact.IsPressed())) { GameHUD.Hint(RoomDirector.Format("You're in the searchlight, it won't let you overload! Shrink ({Shrink}) to make it lose you, then grow back and hold {Interact}."), 3f); hintCooldown = 3f; }
                        holdProgress = 0f;
                    }
                    else if (GameInput.Interact.IsPressed())
                    {
                        holdProgress += Time.deltaTime;
                        if (idleGlow) idleGlow.SetActive(Mathf.Repeat(Time.time * (6f + holdProgress * 10f), 1f) > 0.3f); // coils flicker faster
                        GameHUD.Hint($"Overloading... {Mathf.RoundToInt(100f * Mathf.Clamp01(holdProgress / holdToSmash))}%", 0.3f);
                        if (holdProgress >= holdToSmash) { Smash(); return; }
                    }
                    else
                    {
                        if (holdProgress > 0f && idleGlow) idleGlow.SetActive(true);
                        holdProgress = Mathf.Max(0f, holdProgress - Time.deltaTime * 0.5f);
                        if (hintCooldown <= 0f) { GameHUD.Hint(RoomDirector.Format("Hold {Interact} to overload the pylon. Stay out of the searchlight!"), 2f); hintCooldown = 2.2f; }
                    }
                }
                else if (bigOnly && !isBig)
                {
                    if (hintCooldown <= 0f) { GameHUD.Hint(RoomDirector.Format("Too strong for you at this size. Grow with {Grow}, then press {Interact} (or land on it)."), 2f); hintCooldown = 2.2f; }
                }
                else
                {
                    if (GameInput.Interact.WasPressedThisFrame()) { Smash(); return; }
                    if (hintCooldown <= 0f) { GameHUD.Hint(RoomDirector.Format("Press {Interact} to smash it (or jump on it)!"), 2f); hintCooldown = 2.2f; }
                }
            }
        }
        if (!Done && visual && spinVisual)
        {
            visual.transform.Rotate(0, 40 * Time.deltaTime, 0, Space.World);
            visual.transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2f) * bobAmount;
        }
    }

    void OnDestroy() { if (subscribed && Player) Player.Landed -= OnLanded; }

    void OnLanded(float fallSpeed)
    {
        if (Done || !Player) return;
        if (holdToSmash > 0f) return; // overload-only nodes (Room 1 pylons): jumping on them does nothing
        if (fallSpeed < minFallSpeed) return;
        if (bigOnly && !(PlayerSize && PlayerSize.Size == global::PlayerSize.Big)) return;
        var p = Player.transform.position; p.y = 0;
        var h = transform.position; h.y = 0;
        if (Vector3.Distance(p, h) > radius * (PlayerSize ? Mathf.Max(1f, PlayerSize.CurrentScale * 0.6f) : 1f)) return;
        Smash();
    }

    void NearHint()
    {
        var d = Vector3.Distance(Player.transform.position, transform.position);
        if (d < radius * 1.5f) GameHUD.Hint(RoomDirector.Format("Too small to break it. Grow with {Grow} and land on it!"), 3f);
    }

    public void Smash()
    {
        if (Done) return;
        if (breakEffect) Destroy(Instantiate(breakEffect, transform.position, Quaternion.identity), 6f);
        DustPuff.Spawn(transform.position, 3f);
        OneShot(transform.position, smashSound);
        CameraShake.Add(0.6f);
        Rumble.BossHit();
        if (idleGlow) idleGlow.SetActive(false);
        if (visual && topple) StartCoroutine(Topple());
        else if (visual) visual.SetActive(false);
        Complete();
    }

    IEnumerator Topple()
    {
        var t0 = visual.transform;
        var dir = toppleToward - transform.position; dir.y = 0;
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        var axis = Vector3.Cross(Vector3.up, dir.normalized);
        var pivot = transform.position;
        float done = 0f;
        for (float t = 0; t < 0.9f; t += Time.deltaTime)
        {
            float a = Mathf.Lerp(0f, 88f, (t / 0.9f) * (t / 0.9f)); // accelerates as it falls
            t0.RotateAround(pivot, axis, a - done); done = a;
            yield return null;
        }
        t0.RotateAround(pivot, axis, 88f - done);
        DustPuff.Spawn(transform.position + dir.normalized * 2f, 3f);
        CameraShake.Add(0.4f);
    }
}

