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

    Vector3 home;
    bool subscribed;

    void Start() { home = transform.position; }

    void Update()
    {
        if (!subscribed && Player) { Player.Landed += OnLanded; subscribed = true; }
        if (!Done && visual)
        {
            visual.transform.Rotate(0, 40 * Time.deltaTime, 0, Space.World);
            visual.transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2f) * bobAmount;
        }
    }

    void OnDestroy() { if (subscribed && Player) Player.Landed -= OnLanded; }

    void OnLanded(float fallSpeed)
    {
        if (Done || !Player) return;
        if (bigOnly && PlayerSize && PlayerSize.Size != global::PlayerSize.Big) { NearHint(); return; }
        if (fallSpeed < minFallSpeed) return;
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
        DustPuff.Spawn(transform.position, 3f, new Color(1f, 0.6f, 0.9f));
        OneShot(transform.position, smashSound);
        CameraShake.Add(0.6f);
        Rumble.BossHit();
        if (visual) visual.SetActive(false);
        Complete();
    }
}

