using UnityEngine;

/// <summary>
/// Adam at home: turns his head (and body, when needed) to look at whoever he's watching
/// (Clara, unless something more interesting happens), and trots after her when she walks away.
/// </summary>
public class AdamCompanion : MonoBehaviour
{
    public bool follow = true;
    public float followDistance = 1.6f;   // stops this close to her
    public float startDistance = 2.4f;    // starts walking when she's further than this
    public float walkSpeed = 2.4f;
    /// <summary>What he looks at; null = Clara.</summary>
    public Transform lookTarget;

    Animator anim;
    Transform head;
    bool walking;
    float headWeight;

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        if (anim && anim.isHuman) head = anim.GetBoneTransform(HumanBodyBones.Head);
        if (!head) foreach (var t in GetComponentsInChildren<Transform>()) if (t.name.ToLowerInvariant().Contains("head")) { head = t; break; }
    }

    Transform Clara { get { var p = FindAnyObjectByType<PlayerController>(); return p ? p.transform : null; } }

    Vector3 LookPoint(Transform t)
    {
        if (!t) return transform.position + transform.forward * 3f + Vector3.up;
        var a = t.GetComponentInChildren<Animator>();
        var h = a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
        return h ? h.position : t.position + Vector3.up * 1.5f * t.lossyScale.y;
    }

    void Update()
    {
        var clara = Clara;
        var target = lookTarget ? lookTarget : clara;
        if (!target) return;

        var to = target.position - transform.position; to.y = 0;
        float dist = to.magnitude;
        if (follow && !lookTarget && clara)
        {
            if (!walking && dist > startDistance) walking = true;
            if (walking && dist < followDistance) walking = false;
            if (walking)
            {
                var step = to.normalized * walkSpeed * Mathf.Clamp01((dist - followDistance) / 1.2f + 0.4f) * Time.deltaTime;
                var origin = transform.position + Vector3.up * 0.35f;
                // Don't walk through furniture: stop if something is right in front.
                if (!Physics.SphereCast(origin, 0.15f, to.normalized, out _, step.magnitude + 0.25f, ~LayerMask.GetMask("Player", "Ignore Raycast"), QueryTriggerInteraction.Ignore))
                {
                    var next = transform.position + step;
                    if (Physics.Raycast(next + Vector3.up * 0.6f, Vector3.down, out var g, 1.5f, ~LayerMask.GetMask("Player", "Ignore Raycast"), QueryTriggerInteraction.Ignore)) next.y = g.point.y;
                    transform.position = next;
                }
                else walking = false;
            }
        }
        else walking = false;

        // Body turns when she's well off to the side, or while walking.
        if (dist > 0.05f)
        {
            float off = Vector3.Angle(transform.forward, to);
            if (walking || off > 55f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), (walking ? 360f : 200f) * Time.deltaTime);
        }
    }

    void LateUpdate()
    {
        // Head turn on top of the animation, so he really looks at her face.
        var target = lookTarget ? lookTarget : Clara;
        if (!head || !target) return;
        headWeight = Mathf.MoveTowards(headWeight, 1f, Time.deltaTime * 2f);
        var dir = LookPoint(target) - head.position;
        if (dir.sqrMagnitude < 0.0001f) return;
        var flat = transform.forward;
        // Limit the turn so his neck doesn't twist unnaturally.
        var clamped = Vector3.RotateTowards(flat, dir.normalized, 70f * Mathf.Deg2Rad, 0f);
        var want = Quaternion.FromToRotation(transform.forward, clamped);
        head.rotation = Quaternion.Slerp(head.rotation, want * head.rotation, 0.85f * headWeight);
    }
}
