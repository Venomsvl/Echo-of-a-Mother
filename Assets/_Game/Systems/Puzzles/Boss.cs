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

    float attackTimer, angle, stun;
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

    void OnHurt()
    {
        int left = 0;
        foreach (var n in weakPoints) if (n && !n.Done) left++;
        Game.I.ShowBoss(displayName, weakPoints.Length == 0 ? 0 : (float)left / weakPoints.Length);
        if (hurtSound) voice.PlayOneShot(hurtSound);
        stun = 2f;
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
            body.position = start + Random.insideUnitSphere * 0.15f * (1 - k) + (kind == Kind.Drone ? Vector3.down * k * k * hoverHeight : Vector3.zero);
            body.Rotate(0, 200 * Time.deltaTime * k, 0);
            if (kind != Kind.Drone) body.localScale = baseScale * (1f - k * 0.9f);
            yield return null;
        }
        if (defeatEffect) Destroy(Instantiate(defeatEffect, body.position, Quaternion.identity), 6f);
        DustPuff.Spawn(body.position, 4f);
        Game.I.ShowBoss(null);
        if (kind != Kind.Drone) body.gameObject.SetActive(false);
        Complete();
    }

    void Update()
    {
        if (!active || !Player) return;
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
                if (stun > 0) break;
                var to = target - body.position; to.y = 0;
                if (to.magnitude > 1.2f)
                {
                    var step = to.normalized * moveSpeed * Time.deltaTime;
                    var next = body.position + step;
                    var fromCenter = next - arenaCenter; fromCenter.y = 0;
                    if (fromCenter.magnitude < arenaRadius) body.position = next;
                }
                Face(target);
                bool bigPlayer = PlayerSize && PlayerSize.Size == global::PlayerSize.Big;
                if (to.magnitude < 1.4f && !bigPlayer) Hit(to.normalized, 7f);
                break;
            case Kind.Giant:
                Face(target);
                break;
        }

        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0 && stun <= 0)
        {
            attackTimer = attackInterval * Random.Range(0.8f, 1.2f);
            StartCoroutine(Attack());
        }
    }

    void Face(Vector3 target)
    {
        var d = target - body.position; d.y = 0;
        if (d.sqrMagnitude > 0.01f) body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(d), Time.deltaTime * 3f);
    }

    IEnumerator Attack()
    {
        if (attackSound) voice.PlayOneShot(attackSound);
        if (kind == Kind.Giant)
        {
            // Telegraphed slam: a ring that expands from the giant's feet. Jump over it.
            CameraShake.Add(0.5f);
            var ring = CreateRing(new Color(0.55f, 0.3f, 1f));
            var c = body.position; c.y = arenaCenter.y + 0.05f;
            for (float r = 0.5f; r < arenaRadius * 1.3f; r += Time.deltaTime * 9f)
            {
                ring.transform.position = c;
                ring.transform.localScale = new Vector3(r * 2, 0.05f, r * 2);
                if (Player)
                {
                    var pp = Player.transform.position; var flat = pp - c; flat.y = 0;
                    if (Mathf.Abs(flat.magnitude - r) < 0.6f && Player.IsGrounded && pp.y - c.y < 0.6f) Hit(flat.normalized, 9f);
                }
                yield return null;
            }
            Destroy(ring);
        }
        else
        {
            // Slow homing pulse.
            var orb = projectileVisual ? Instantiate(projectileVisual) : CreateOrb(kind == Kind.Drone ? new Color(1f, 0.25f, 0.3f) : new Color(1f, 0.7f, 0.2f));
            orb.transform.position = body.position + Vector3.up * (kind == Kind.Drone ? -0.5f : 1.2f);
            for (float t = 0; t < 5f && orb; t += Time.deltaTime)
            {
                var aim = Player.transform.position + Vector3.up * 0.5f * Player.transform.localScale.y;
                orb.transform.position = Vector3.MoveTowards(orb.transform.position, aim, Time.deltaTime * 5f);
                if (Vector3.Distance(orb.transform.position, aim) < 0.4f + 0.3f * Player.transform.localScale.y)
                {
                    var dir = aim - body.position; dir.y = 0;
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
        Player.AddImpulse(dir * force + Vector3.up * force * 0.6f);
        if (PlayerSize) PlayerSize.StealCell();
        CameraShake.Add(0.4f);
        Rumble.Pulse(0.6f, 0.4f, 0.2f);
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
