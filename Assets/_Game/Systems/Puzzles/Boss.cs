using System.Linq;
using System.Collections;
using UnityEngine;

/// <summary>
/// One boss script, three personalities:
/// - Drone (Warden-7): hovers around the arena and fires slow pulses that knock Clara back.
/// - Stalker (Ripjaw): runs at Clara on the ground, lunges, steals an energy cell on contact.
/// - Giant (the Shadow): looms over the arena and slams the ground, sending shockwaves.
/// It is defeated by smashing all of its SmashNode weak points (land on them while Big).
/// </summary>
public class Boss : Objective
{
    public enum Kind { Drone, Stalker, Giant }
    public Kind kind;
    public string displayName = "Boss";
    public SmashNode[] weakPoints = new SmashNode[0];
    public Transform body;
    public Vector3 arenaCenter;

    public override Vector3 MarkerPosition
    {
        get
        {
            // Point at the nearest weak point still standing.
            SmashNode best = null; float bd = float.MaxValue;
            var from = Player ? Player.transform.position : transform.position;
            foreach (var n in weakPoints)
                if (n && !n.Done) { float d = (n.transform.position - from).sqrMagnitude; if (d < bd) { bd = d; best = n; } }
            return best ? best.transform.position : (body ? body.position : arenaCenter);
        }
    }
    public float arenaRadius = 10f;
    public float moveSpeed = 3f;
    public float attackInterval = 3.5f;
    public float hoverHeight = 4f;
    public GameObject projectileVisual;
    public AudioClip attackSound, hurtSound, defeatSound;
    public GameObject defeatEffect;
    public bool active;
    [Header("Ground creatures (Stalker)")]
    public Animator animator;          // optional: "Speed" float, "Attack"/"Roar"/"Hurt"/"Die" triggers
    public float contactRange = 1.4f;  // how close counts as a bite
    public bool chargeAttack;          // roar, then a straight charge Clara can sidestep
    public float leash = 1f;
    public bool mixShots;              // Giant: shadow orbs between slams in the second half of the fight
    public float ringSpeed = 9f, muzzleHeight = 3.5f;           // how far past the arena it will follow her (x arenaRadius)
    public bool snapToGround;          // walk on uneven ground (jungle) instead of a flat plane
    bool charging;
    Vector3 lastPos;
    [Header("Drone searchlight (Warden-7)")]
    public Light searchlight;          // aimed at the spot it is searching
    public Transform spotRing;         // the lit circle on the floor
    public float spotRadius = 2.2f, spotSpeed = 3.4f;
    Vector3 spot; bool spotted, spotInit;
    /// <summary>The drone's searchlight is on Clara (and she's not Small enough to hide).</summary>
    public bool Spotted => spotted;
    /// <summary>When any boss's searchlight last had Clara (pylons check this to interrupt an overload).</summary>
    public static float LastSpottedTime = -10f;

    float attackTimer, angle, stun;
    public float lostGrace = 3.5f;      // drone: seconds the searchlight keeps searching after Clara grows back
    float lostTimer, searchRetarget;
    Vector3 searchGoal;
    bool toldLost;
    Vector3 velocity;
    AudioSource voice;

    void Start()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 0.5f; voice.minDistance = 8f;
        if (!body) body = transform;
        foreach (var n in weakPoints) if (n) n.Completed += _ => OnHurt();
        attackTimer = attackInterval;
    }

    public override void BeginObjective() { base.BeginObjective(); Activate(); }

    public void Activate()
    {
        active = true;
        Game.I.ShowBoss(displayName, 1f);
    }

    /// <summary>Something it fears (Adam's robot): it reels back and can't attack for a while.</summary>
    public void Repel(Vector3 from, float seconds)
    {
        stun = Mathf.Max(stun, seconds);
        attackTimer = Mathf.Max(attackTimer, seconds);
        if (kind == Kind.Giant) StartCoroutine(Reel(from));
    }

    IEnumerator Reel(Vector3 from)
    {
        var away = body.position - from; away.y = 0; away = away.sqrMagnitude > 0.01f ? away.normalized : -body.forward;
        Vector3 a = body.position, b = arenaCenter + Vector3.ClampMagnitude(a + away * 3f - arenaCenter, arenaRadius * 0.8f); b.y = a.y;
        var s0 = body.localScale;
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            float k = t / 0.6f;
            body.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, k));
            body.localScale = s0 * (1f - Mathf.Sin(k * Mathf.PI) * 0.15f); // flinches smaller
            yield return null;
        }
        body.localScale = s0;
    }

    void OnHurt()
    {
        int left = 0;
        foreach (var n in weakPoints) if (n && !n.Done) left++;
        Game.I.ShowBoss(displayName, weakPoints.Length == 0 ? 0 : (float)left / weakPoints.Length);
        if (hurtSound) voice.PlayOneShot(hurtSound);
        if (animator) animator.SetTrigger(left == 0 ? "Die" : "Hurt");
        stun = 2f;
        // Each hit makes it angrier: attacks come quicker and it moves faster.
        attackInterval = Mathf.Max(1.4f, attackInterval * 0.82f);
        moveSpeed *= 1.12f;
        StartCoroutine(Flinch());
        if (left == 0) StartCoroutine(Defeat());
        else GameHUD.Hint(left + (left == 1 ? " weak point left!" : " weak points left!"), 3f);
    }

    IEnumerator Flinch()
    {
        var baseScale = body.localScale;
        for (float t = 0; t < 0.5f; t += Time.deltaTime)
        {
            body.localScale = baseScale * (1f + Mathf.Sin(t * 40f) * 0.06f * (1f - t / 0.5f));
            yield return null;
        }
        body.localScale = baseScale;
    }

    IEnumerator Defeat()
    {
        active = false;
        if (defeatSound) voice.PlayOneShot(defeatSound);
        CameraShake.Add(1f);
        Rumble.BossHit();
        var start = body.position;
        var baseScale = body.localScale;
        for (float t = 0; t < 2.2f; t += Time.deltaTime)
        {
            float k = t / 2.2f;
            // The drone drops onto open floor in the middle of the arena (always within reach), resting on it, not sunk into it.
            var crash = arenaCenter + Vector3.up * 0.8f;
            body.position = (kind == Kind.Drone ? Vector3.Lerp(start, crash, k * k) : start) + Random.insideUnitSphere * 0.15f * (1 - k);
            if (animator && kind == Kind.Stalker) { yield return null; continue; } // its death animation plays
            body.Rotate(0, 200 * Time.deltaTime * k, 0);
            if (kind != Kind.Drone) body.localScale = baseScale * (1f - k * 0.9f);
            yield return null;
        }
        if (defeatEffect) Destroy(Instantiate(defeatEffect, body.position, Quaternion.identity), 6f);
        DustPuff.Spawn(body.position, kind == Kind.Drone ? 1.5f : 4f);
        Game.I.ShowBoss(null);
        if (kind != Kind.Drone && !(animator && kind == Kind.Stalker)) body.gameObject.SetActive(false);
        Complete();
    }

    void Update()
    {
        if (!active || !Player) return;
        if (Freezable.IsFrozen(this)) return; // held by the Stasis Beam
        stun -= Time.deltaTime;
        var target = Player.transform.position;
        switch (kind)
        {
            case Kind.Drone:
                angle += Time.deltaTime * moveSpeed / Mathf.Max(1f, arenaRadius) * (stun > 0 ? 0.2f : 1f);
                var orbit = arenaCenter + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * arenaRadius * 0.6f + Vector3.up * (hoverHeight + Mathf.Sin(Time.time * 1.7f) * 0.4f);
                body.position = Vector3.SmoothDamp(body.position, orbit, ref velocity, 0.8f);
                Face(target);
                break;
            case Kind.Stalker:
                if (stun > 0 || charging) break;
                var to = target - body.position; to.y = 0;
                if (to.magnitude > contactRange * 0.85f)
                {
                    var step = to.normalized * moveSpeed * Time.deltaTime;
                    var next = body.position + step;
                    var fromCenter = next - arenaCenter; fromCenter.y = 0;
                    if (fromCenter.magnitude < arenaRadius * leash) body.position = Snap(next);
                }
                Face(target);
                bool bigPlayer = PlayerSize && PlayerSize.Size == global::PlayerSize.Big;
                if (to.magnitude < contactRange && (!bigPlayer || chargeAttack)) { if (animator) animator.SetTrigger("Attack"); Hit(to.normalized, 7f); }
                break;
            case Kind.Giant:
                Face(target);
                break;
        }

        if (animator)
        {
            var mv = body.position - lastPos; mv.y = 0;
            animator.SetFloat("Speed", Time.deltaTime > 0 ? mv.magnitude / Time.deltaTime : 0f);
        }
        lastPos = body.position;

        bool hidden = false;
        if (kind == Kind.Drone && (searchlight || spotRing))
        {
            // The searchlight drifts after Clara. Small, she's too little for it to pick out;
            // caught in it at Normal or Big size, the drone locks on and fires much faster.
            var floorY = arenaCenter.y + 0.04f;
            var pp = Player.transform.position;
            if (!spotInit) { spot = new Vector3(body.position.x, floorY, body.position.z); spotInit = true; }
            bool small = PlayerSize && PlayerSize.Size == global::PlayerSize.Small;
            // Shrinking makes the light lose her: it sweeps the room at random, and keeps searching for a few
            // seconds after she grows back. That's the window to overload a pylon.
            if (small) { if (lostTimer <= 0f) searchRetarget = 0f; lostTimer = lostGrace; }
            else if (lostTimer > 0f) { lostTimer -= Time.deltaTime; if (!toldLost) { toldLost = true; GameHUD.Hint("The searchlight lost you! Quick, overload a pylon before it finds you.", 2.5f); } }
            if (lostTimer <= 0f) toldLost = false;
            Vector3 goal;
            if (lostTimer > 0f)
            {
                searchRetarget -= Time.deltaTime;
                if (searchRetarget <= 0f || (spot - searchGoal).magnitude < 0.3f)
                {
                    searchRetarget = 1.6f;
                    for (int tries = 0; tries < 6; tries++)
                    {
                        var rnd = Random.insideUnitCircle * arenaRadius * 0.85f;
                        searchGoal = new Vector3(arenaCenter.x + rnd.x, floorY, arenaCenter.z + rnd.y);
                        var away = searchGoal - pp; away.y = 0;
                        if (away.magnitude > spotRadius * 2.5f) break; // search somewhere she isn't
                    }
                }
                goal = searchGoal;
            }
            else goal = new Vector3(pp.x, floorY, pp.z);
            spot = Vector3.MoveTowards(spot, goal, spotSpeed * (stun > 0 ? 0.3f : 1f) * Time.deltaTime);
            var fl = pp - spot; fl.y = 0;
            bool wasSpotted = spotted;
            spotted = !small && fl.magnitude < spotRadius;
            if (spotted) { LastSpottedTime = Time.time; lostTimer = 0f; }
            hidden = small && !spotted;
            if (spotted && !wasSpotted) { GameHUD.Hint("SPOTTED! Get out of the light, or shrink to hide!", 1.6f); if (attackTimer > 0.9f) attackTimer = 0.9f; }
            var col = spotted ? new Color(1f, 0.2f, 0.25f) : new Color(1f, 0.95f, 0.8f);
            if (spotRing) { spotRing.position = spot; spotRing.localScale = new Vector3(spotRadius * 2f, spotRing.localScale.y, spotRadius * 2f); var rr = spotRing.GetComponent<Renderer>(); if (rr) rr.material.color = new Color(col.r, col.g, col.b, 0.28f); }
            if (searchlight) { searchlight.transform.rotation = Quaternion.LookRotation(spot - searchlight.transform.position); searchlight.color = col; }
        }

        attackTimer -= Time.deltaTime * (spotted ? 2.4f : hidden ? 0f : 1f);
        if (attackTimer <= 0 && stun <= 0 && !charging)
        {
            attackTimer = attackInterval * Random.Range(0.8f, 1.2f);
            StartCoroutine(Attack());
        }
    }

    Vector3 Snap(Vector3 p)
    {
        if (!snapToGround) return p;
        int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 10f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (!h.transform.IsChildOf(transform)) { p.y = h.point.y; break; }
        return p;
    }

    void Face(Vector3 target)
    {
        var d = target - body.position; d.y = 0;
        if (d.sqrMagnitude > 0.01f) body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(d), Time.deltaTime * 3f);
    }

    IEnumerator Attack()
    {
        if (attackSound) voice.PlayOneShot(attackSound);
        if (kind == Kind.Stalker && chargeAttack)
        {
            // Roar (the warning), lock onto where Clara is, then charge in a straight line.
            charging = true;
            if (animator) animator.SetTrigger("Roar");
            CameraShake.Add(0.35f);
            for (float t = 0; t < 1.1f; t += Time.deltaTime) { if (Player) Face(Player.transform.position); yield return null; }
            var dir = Player ? Player.transform.position - body.position : body.forward; dir.y = 0; dir = dir.normalized;
            body.rotation = Quaternion.LookRotation(dir);
            for (float t = 0; t < 1.3f; t += Time.deltaTime)
            {
                var next = body.position + dir * moveSpeed * 3.2f * Time.deltaTime;
                var fc = next - arenaCenter; fc.y = 0;
                if (fc.magnitude > arenaRadius * leash) break;
                body.position = Snap(next);
                if (Player)
                {
                    var d = Player.transform.position - body.position; d.y = 0;
                    // Being Big doesn't save you from a charging dinosaur.
                    if (d.magnitude < contactRange * 1.1f) { Hit(dir, 10f); break; }
                }
                yield return null;
            }
            stun = 0.8f; // winded after a charge: the moment to run for a tree
            charging = false;
            yield break;
        }
        if (kind == Kind.Giant)
        {
            giantAttacks++;
            int left = 0; foreach (var n in weakPoints) if (n && !n.Done) left++;
            bool lateFight = left <= weakPoints.Length / 2;
            // Later in the fight it mixes in shadow orbs, and slams twice in a row.
            if (mixShots && lateFight && giantAttacks % 2 == 0) { yield return FireOrb(); yield break; }
            StartCoroutine(SlamRing());
            if (lateFight) { yield return new WaitForSeconds(0.8f); StartCoroutine(SlamRing()); }
            yield break;
        }
        yield return FireOrb();
    }

    int giantAttacks;

    /// <summary>A shockwave that rolls out from the giant's feet, drawn ON the floor (it follows every
    /// bump and step). Jump over it.</summary>
    IEnumerator SlamRing()
    {
        CameraShake.Add(0.5f);
        var go = new GameObject("Shockwave");
        var line = go.AddComponent<LineRenderer>();
        line.loop = true; line.positionCount = 72; line.useWorldSpace = true;
        line.startWidth = line.endWidth = 0.32f;
        line.material = Glow(new Color(0.55f, 0.3f, 1f));
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        var c = body.position;
        for (float r = 0.5f; r < arenaRadius * 1.3f; r += Time.deltaTime * ringSpeed)
        {
            for (int i = 0; i < 72; i++)
            {
                float a = i / 72f * Mathf.PI * 2f;
                var p = new Vector3(c.x + Mathf.Cos(a) * r, arenaCenter.y, c.z + Mathf.Sin(a) * r);
                foreach (var h in Physics.RaycastAll(p + Vector3.up * 5f, Vector3.down, 10f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                    if (!h.transform.IsChildOf(transform)) { p.y = h.point.y; break; }
                line.SetPosition(i, p + Vector3.up * 0.08f);
            }
            if (Player)
            {
                var pp = Player.transform.position; var flat = pp - c; flat.y = 0;
                if (Mathf.Abs(flat.magnitude - r) < 0.6f && Player.IsGrounded) Hit(flat.normalized, 9f);
            }
            yield return null;
        }
        Destroy(go);
    }

    IEnumerator FireOrb()
    {
        {
            // Telegraphed shot: the orb charges up under the boss (growing, brightening), then flies
            // in a STRAIGHT line at where Clara was. Sidestep it, or duck under it (crawl / shrink).
            var color = kind == Kind.Drone ? new Color(1f, 0.25f, 0.3f) : kind == Kind.Giant ? new Color(0.55f, 0.3f, 1f) : new Color(1f, 0.7f, 0.2f);
            var orb = projectileVisual ? Instantiate(projectileVisual) : CreateOrb(color);
            Vector3 Muzzle() => body.position + Vector3.up * (kind == Kind.Drone ? -0.7f : kind == Kind.Giant ? muzzleHeight : 1.2f);
            float charge = 0.9f;
            for (float t = 0; t < charge && orb; t += Time.deltaTime)
            {
                orb.transform.position = Muzzle();
                orb.transform.localScale = Vector3.one * Mathf.Lerp(0.1f, 0.5f, t / charge);
                yield return null;
            }
            if (!orb || !Player) yield break;
            var start = Muzzle();
            var aimAt = Player.transform.position + Vector3.up * 0.9f * Player.transform.localScale.y + Player.Velocity * 0.15f;
            var dirShot = (aimAt - start).normalized;
            float speed = kind == Kind.Drone ? 13f : 11f;
            int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
            for (float t = 0; t < 4f && orb; t += Time.deltaTime)
            {
                var from = orb.transform.position;
                var step = dirShot * speed * Time.deltaTime;
                bool wall = false;
                if (t > 0.15f) // clear of the boss's own body first
                    foreach (var rh in Physics.RaycastAll(from, dirShot, step.magnitude, mask, QueryTriggerInteraction.Ignore))
                        if (!rh.transform.IsChildOf(transform) && !rh.transform.IsChildOf(Player.transform)) { wall = true; break; }
                // Warden-7's bolts burn straight through the lab clutter (they used to fizzle on every
                // ceiling strut and table): only the floor stops them. Dodge by moving or hiding Small.
                if (kind == Kind.Drone) { if (orb.transform.position.y < arenaCenter.y - 0.1f) break; }
                else if (wall) break; // hit a wall or cover
                orb.transform.position = from + step;
                // Hit test against Clara's body: lower when crawling, smaller when Small.
                float sc = Player.transform.localScale.y;
                float h = (Player.Crawling ? 0.35f : 0.9f) * sc;
                var c = Player.transform.position + Vector3.up * h;
                float reach = 0.3f + (Player.Crawling ? 0.2f : 0.3f) * sc;
                var closest = Vector3.Distance(orb.transform.position, c);
                if (closest < reach)
                {
                    var dir = dirShot; dir.y = 0;
                    Hit(dir.normalized, 6f);
                    break;
                }
                yield return null;
            }
            if (orb) { DustPuff.Spawn(orb.transform.position, 0.6f); Destroy(orb); }
        }
    }

    float lastHit;
    void Hit(Vector3 dir, float force)
    {
        if (Time.time - lastHit < 1.2f) return;
        lastHit = Time.time;
        var knock = dir * force + Vector3.up * force * 0.6f;
        var hp = Player.GetComponent<PlayerHealth>();
        if (hp) hp.Damage(1, knock);
        else { Player.AddImpulse(knock); CameraShake.Add(0.4f); }
        if (kind == Kind.Stalker && PlayerSize) PlayerSize.StealCell(); // Ripjaw also snatches an energy cell
    }

    static GameObject CreateOrb(Color c)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(g.GetComponent<Collider>());
        g.transform.localScale = Vector3.one * 0.45f;
        g.GetComponent<Renderer>().material = Glow(c);
        var l = g.AddComponent<Light>(); l.color = c; l.range = 4; l.intensity = 3;
        return g;
    }

    static GameObject CreateRing(Color c)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().material = Glow(c);
        return g;
    }

    static Material Glow(Color c)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", c * 2f);
        return m;
    }
}
