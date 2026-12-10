using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Clara's health: 5 hearts shown on the HUD. A hit costs a heart, knocks her back and gives a
/// short invulnerable window (she flickers). Hearts slowly come back if she avoids damage.
/// At zero she's knocked out and gets back up at the last checkpoint (the start of the current
/// objective) with full health. Bosses keep the progress you made against them.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour
{
    public int maxHearts = 5;
    public float invulnerableSeconds = 1.3f;
    public float regenDelay = 7f, regenEvery = 5f;
    public AudioClip hurtSound;

    public static PlayerHealth I { get; private set; }
    public int Hearts { get; private set; }
    public bool Invulnerable => Time.time - lastHit < invulnerableSeconds || down;
    public event Action Changed;

    PlayerController pc;
    Vector3 checkpoint; Quaternion checkpointRot;
    float lastHit = -99f, regenTimer;
    bool down;
    Renderer[] renderers;

    void Awake()
    {
        I = this;
        pc = GetComponent<PlayerController>();
        Hearts = maxHearts;
        checkpoint = transform.position; checkpointRot = transform.rotation;
    }

    void Start() => renderers = GetComponentsInChildren<Renderer>();

    public void SetCheckpoint(Vector3 pos, Quaternion rot) { checkpoint = pos; checkpointRot = rot; }

    /// <summary>Returns true if the hit landed (false while invulnerable).</summary>
    public bool Damage(int amount, Vector3 knockback)
    {
        if (Invulnerable || Hearts <= 0) return false;
        lastHit = Time.time;
        regenTimer = 0f;
        Hearts = Mathf.Max(0, Hearts - amount);
        Changed?.Invoke();
        pc.AddImpulse(knockback);
        CameraShake.Add(0.45f);
        Rumble.Pulse(0.7f, 0.5f, 0.25f);
        if (hurtSound) AudioSource.PlayClipAtPoint(hurtSound, transform.position, 0.8f);
        if (Hearts == 0) StartCoroutine(KnockedOut());
        else GameHUD.Hint(Hearts == 1 ? "One heart left! Get out of the line of fire." : "Ouch! Watch for the glow before it fires.", 2.5f);
        return true;
    }

    public void Heal(int amount)
    {
        Hearts = Mathf.Min(maxHearts, Hearts + amount);
        Changed?.Invoke();
    }

    IEnumerator KnockedOut()
    {
        down = true;
        pc.InputLocked = true;
        GameHUD.Hint("Clara is knocked down... she gets back up.", 3f);
        yield return new WaitForSeconds(1.4f);
        pc.Teleport(checkpoint + Vector3.up * 0.1f, checkpointRot);
        Hearts = maxHearts;
        Changed?.Invoke();
        pc.InputLocked = false;
        down = false;
        lastHit = Time.time; // a moment of grace after getting up
    }

    void Update()
    {
        // Fell out of the world (a gap in the scenery): back to the last checkpoint.
        if (!down && transform.position.y < checkpoint.y - 30f) { pc.Teleport(checkpoint + Vector3.up * 0.1f, checkpointRot); GameHUD.Hint("Clara climbs back up.", 2f); }

        // Flicker while invulnerable.
        bool flicker = Invulnerable && !down && Mathf.Repeat(Time.time * 14f, 1f) < 0.5f;
        if (renderers != null) foreach (var r in renderers) if (r && !(r is ParticleSystemRenderer)) r.enabled = !flicker;

        // Slow regeneration when out of danger.
        if (Hearts > 0 && Hearts < maxHearts && Time.time - lastHit > regenDelay)
        {
            regenTimer += Time.deltaTime;
            if (regenTimer >= regenEvery) { regenTimer = 0f; Heal(1); }
        }
    }
}
