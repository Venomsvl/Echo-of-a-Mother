using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Flags]
public enum Tool { None = 0, Grapple = 1, Freeze = 2 }

/// <summary>
/// The tools Clara earns along the way, one per room, each needed to get through the next:
/// - Grapple Glove (built from Warden-7's wreck, Room 1): aim at a glowing hook and pull yourself up to it.
/// - Chrono-Amber (found in Ripjaw's den, Room 2): freeze a moving thing (a laser, the thief, a boss) for a few seconds.
/// Use Tool fires the current one at whatever's nearest the middle of the screen; Switch Tool swaps.
/// </summary>
public class ToolBelt : MonoBehaviour
{
    public static ToolBelt I { get; private set; }
    static Tool owned;                       // kept for the whole run, across rooms
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetRun() => owned = Tool.None;

    public static bool Has(Tool t) => (owned & t) != 0;
    public static void Own(Tool tools) => owned |= tools;
    public static void ResetTools() { owned = Tool.None; if (I) I.current = Tool.None; }
    public static void Grant(Tool t)
    {
        bool isNew = !Has(t);
        owned |= t;
        if (I) I.current = t;
        if (isNew) GameHUD.Hint(RoomDirector.Format(t == Tool.Grapple
            ? "NEW TOOL: Grapple Glove. Aim at a glowing hook and press {UseTool} to pull yourself up to it."
            : "NEW TOOL: Chrono-Amber. Aim at something moving and press {UseTool} to freeze it in time. {SwitchTool} swaps tools."), 8f);
    }
    public static string Name(Tool t) => t == Tool.Grapple ? "Grapple Glove" : t == Tool.Freeze ? "Chrono-Amber" : "";

    public Tool current;
    public Component Target { get; private set; }
    public float Cooldown01 => freezeCooldown <= 0 ? 0 : freezeCooldown / FreezeCooldown;
    public bool Busy => busy;

    const float GrappleRange = 22f, FreezeRange = 18f, FreezeSeconds = 5f, FreezeCooldown = 6.5f;
    PlayerController player;
    LineRenderer line;
    bool busy;
    float freezeCooldown;

    void Awake()
    {
        I = this;
        player = GetComponent<PlayerController>();
        var go = new GameObject("ToolLine");
        line = go.AddComponent<LineRenderer>();
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.positionCount = 2; line.enabled = false;
        line.numCapVertices = 4;
    }

    GameObject glove, amberGem;

    void Start()
    {
        // What she's earned is visible on her: the glove on her right hand, the amber at her belt.
        var anim = GetComponentInChildren<Animator>();
        if (!anim || !anim.isHuman) return;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        Material M(Color c, Color e) { var m = new Material(lit); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.6f); if (e.maxColorComponent > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e); } return m; }
        var hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
        float s = anim.transform.lossyScale.y;
        if (hand)
        {
            glove = new GameObject("GrappleGlove"); glove.transform.SetParent(hand, false);
            var g1 = Part(PrimitiveType.Cube, glove.transform, new Vector3(0.09f, 0.035f, 0.1f) * s, M(new Color(0.25f, 0.27f, 0.32f), Color.black));
            var g2 = Part(PrimitiveType.Cylinder, glove.transform, new Vector3(0.05f, 0.01f, 0.05f) * s, M(Color.black, new Color(0.35f, 0.9f, 1f) * 3f));
            g2.transform.position = glove.transform.position + glove.transform.up * 0.025f * s;
        }
        if (hips)
        {
            amberGem = new GameObject("ChronoAmber"); amberGem.transform.SetParent(hips, false);
            amberGem.transform.position = hips.position + anim.transform.right * 0.17f * s + anim.transform.forward * 0.05f * s;
            Part(PrimitiveType.Sphere, amberGem.transform, new Vector3(0.05f, 0.07f, 0.05f) * s, M(new Color(1f, 0.6f, 0.1f), new Color(1f, 0.55f, 0.1f) * 2.5f));
        }
    }

    GameObject Part(PrimitiveType type, Transform parent, Vector3 worldSize, Material m)
    {
        var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        var ls = parent.lossyScale;
        g.transform.localScale = new Vector3(worldSize.x / Mathf.Max(ls.x, 0.001f), worldSize.y / Mathf.Max(ls.y, 0.001f), worldSize.z / Mathf.Max(ls.z, 0.001f));
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.layer = gameObject.layer;
        return g;
    }

    void Update()
    {
        if (glove && glove.activeSelf != Has(Tool.Grapple)) glove.SetActive(Has(Tool.Grapple));
        if (amberGem && amberGem.activeSelf != Has(Tool.Freeze)) amberGem.SetActive(Has(Tool.Freeze));
        if (current == Tool.None || !Has(current)) current = Has(Tool.Grapple) ? Tool.Grapple : Has(Tool.Freeze) ? Tool.Freeze : Tool.None;
        freezeCooldown -= Time.deltaTime;
        if (current == Tool.None || !player) { Target = null; return; }
        bool locked = player.InputLocked || StorySequence.AnyPlaying;
        if (!locked && GameInput.SwitchTool.WasPressedThisFrame() && Has(Tool.Grapple) && Has(Tool.Freeze))
            current = current == Tool.Grapple ? Tool.Freeze : Tool.Grapple;
        Target = busy ? Target : FindTarget();
        if (locked || busy || !GameInput.UseTool.WasPressedThisFrame()) return;
        if (!Target) { GameHUD.Hint(current == Tool.Grapple ? "Nothing to grapple to. Look at a glowing hook." : "Nothing to freeze. Look at something moving.", 2f); return; }
        if (current == Tool.Grapple) StartCoroutine(Grapple((GrappleAnchor)Target));
        else if (freezeCooldown > 0) GameHUD.Hint("The Chrono-Amber is still recharging...", 1.5f);
        else StartCoroutine(FreezeShot((Freezable)Target));
    }

    Vector3 Hand => transform.position + Vector3.up * 1.3f * transform.lossyScale.y + transform.forward * 0.25f * transform.lossyScale.y;

    Component FindTarget()
    {
        var cam = Camera.main;
        if (!cam) return null;
        Component best = null; float bestScore = float.MaxValue;
        int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        IEnumerable<Component> pool = current == Tool.Grapple ? (IEnumerable<Component>)GrappleAnchor.All : Freezable.All;
        float range = current == Tool.Grapple ? GrappleRange : FreezeRange;
        foreach (var c in pool)
        {
            if (!c || !c.gameObject.activeInHierarchy) continue;
            var p = current == Tool.Grapple ? c.transform.position : ((Freezable)c).AimPoint;
            float d = Vector3.Distance(transform.position, p);
            if (d > range || d < 1.2f) continue;
            if (current == Tool.Freeze && ((Freezable)c).Frozen) continue;
            // Aim by facing: only the left/right angle counts (the camera can't tilt far enough to centre
            // a hook high above her), and anything close enough is fair game whichever way she faces.
            var v = p - cam.transform.position; v.y = 0;
            var cf = cam.transform.forward; cf.y = 0;
            float ang = v.sqrMagnitude < 0.01f ? 0f : Vector3.Angle(cf, v);
            if (ang > 40f && d > 8f) continue;
            // Line of sight from Clara's hand (anything hit must belong to the target itself).
            var from = Hand; var dir = p - from;
            if (Physics.Raycast(from, dir.normalized, out var hit, dir.magnitude - 0.4f, mask, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(c.transform)) continue;
            float score = ang + d * 0.4f;
            if (score < bestScore) { bestScore = score; best = c; }
        }
        return best;
    }

    IEnumerator Grapple(GrappleAnchor a)
    {
        busy = true;
        Color c = new Color(0.4f, 0.9f, 1f);
        line.startColor = line.endColor = c;
        float w = 0.05f * Mathf.Max(0.4f, transform.lossyScale.y);
        line.startWidth = line.endWidth = w;
        line.enabled = true;
        if (a.sound) AudioSource.PlayClipAtPoint(a.sound, transform.position, 0.8f);
        // The line shoots out...
        for (float t = 0; t < 0.18f; t += Time.deltaTime)
        {
            line.SetPosition(0, Hand); line.SetPosition(1, Vector3.Lerp(Hand, a.transform.position, t / 0.18f));
            yield return null;
        }
        // ...and reels her in along an arc up and over onto the ledge (a fixed path, so a beam or
        // pipe overhead can't snag her halfway).
        var land = a.LandPoint;
        var start = transform.position;
        float dist = Vector3.Distance(start, land);
        float dur = Mathf.Clamp(dist / a.pullSpeed, 0.45f, 1.6f);
        float lift = Mathf.Max(1.2f, land.y - start.y) * 0.35f + 0.8f;
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / dur);
            // Rise early, travel across late, so she clears the ledge's edge.
            var p = new Vector3(Mathf.Lerp(start.x, land.x, k * k), Mathf.Lerp(start.y, land.y, Mathf.Sqrt(k)), Mathf.Lerp(start.z, land.z, k * k));
            p.y += Mathf.Sin(k * Mathf.PI) * lift;
            var face = land - start; face.y = 0;
            player.Teleport(p, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : transform.rotation);
            line.SetPosition(0, Hand); line.SetPosition(1, a.transform.position);
            yield return null;
        }
        player.Teleport(land + Vector3.up * 0.05f, transform.rotation);        line.enabled = false;
        busy = false;
    }

    IEnumerator FreezeShot(Freezable f)
    {
        busy = true;
        Color c = new Color(1f, 0.68f, 0.15f);
        line.startColor = c; line.endColor = new Color(c.r, c.g, c.b, 0.2f);
        line.startWidth = 0.08f; line.endWidth = 0.02f;
        line.enabled = true;
        for (float t = 0; t < 0.25f; t += Time.deltaTime)
        {
            line.SetPosition(0, Hand); line.SetPosition(1, Vector3.Lerp(Hand, f.AimPoint, t / 0.25f));
            yield return null;
        }
        line.enabled = false;
        f.Freeze(FreezeSeconds);
        freezeCooldown = FreezeCooldown;
        busy = false;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
}
