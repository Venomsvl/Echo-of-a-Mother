using System.Linq;
using UnityEngine;

/// <summary>
/// A velociraptor that hunts Clara: it wakes when <see cref="wakeOn"/> becomes the room's objective,
/// stalks her, telegraphs a lunge (a hiss, a crouch), bites for a heart, then backs off and circles.
/// Any size gets bitten. It can be frozen by the Stasis Beam, and it gives up once <see cref="stopOn"/> is done.
/// </summary>
public class RaptorHunter : MonoBehaviour
{
    public Objective wakeOn, stopOn;
    public Animator animator;
    public float runSpeed = 5.4f, lungeRange = 3.2f, biteRange = 1.6f, cooldown = 2.6f;
    /// <summary>The pack takes turns: after any raptor lunges, none may lunge again for this long.</summary>
    public static float PackGap = 4f;
    static float packNextLunge;
    public AudioClip hiss;
    public Transform home;

    bool awake, lunging;
    float cool, circleSign = 1f, lungeT;
    Vector3 lungeDir, lastPos;
    PlayerController player;

    void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        if (wakeOn) wakeOn.onBegin.AddListener(() => awake = true); else awake = true;
        circleSign = Random.value < 0.5f ? -1f : 1f;
        cool = Random.Range(0.5f, 2f);
        lastPos = transform.position;
    }

    void Update()
    {
        if (!player) player = FindAnyObjectByType<PlayerController>();
        bool stopped = stopOn && stopOn.Done;
        if (!awake || stopped || !player || Freezable.IsFrozen(this) || player.InputLocked)
        {
            if (stopped && home) Move((home.position - transform.position), runSpeed * 0.5f);
            Animate();
            return;
        }
        cool -= Time.deltaTime;
        var to = player.transform.position - transform.position; to.y = 0;
        float d = to.magnitude;

        if (lunging)
        {
            lungeT += Time.deltaTime;
            if (lungeT < 0.45f) Face(to);                       // crouch: the tell
            else
            {
                Move(lungeDir, runSpeed * 2.3f);
                var now = player.transform.position - transform.position; now.y = 0;
                if (now.magnitude < biteRange * Mathf.Max(1f, player.transform.lossyScale.y * 0.7f))
                {
                    var hp = player.GetComponent<PlayerHealth>();
                    if (hp) hp.Damage(1, lungeDir * 6f + Vector3.up * 3f);
                    EndLunge();
                }
                else if (lungeT > 1.05f) EndLunge();
            }
        }
        else if (cool <= 0 && d < lungeRange && Time.time >= packNextLunge)
        {
            lunging = true; lungeT = 0; lungeDir = to.normalized;
            if (animator) animator.SetTrigger("Attack");
            if (hiss) AudioSource.PlayClipAtPoint(hiss, transform.position, 0.8f);
        }
        else if (cool > 0 && d < 6f)
        {
            // Backing off: circle her at a distance, waiting for the next opening.
            var side = Vector3.Cross(Vector3.up, to.normalized) * circleSign;
            var away = d < 4.5f ? -to.normalized : Vector3.zero;
            Move((side + away).normalized, runSpeed * 0.6f); // faces where it's going (no moonwalking)
        }
        else Move(to, runSpeed);
        Animate();
    }

    static bool BigPrey { get { var sd = Object.FindAnyObjectByType<SizeDevice>(); return sd && sd.Size == PlayerSize.Big; } } // Big Clara makes them warier

    void EndLunge() { lunging = false; packNextLunge = Time.time + PackGap; cool = cooldown * Random.Range(0.8f, 1.25f) * (BigPrey ? 1.6f : 1f); if (Random.value < 0.4f) circleSign = -circleSign; }

    void Move(Vector3 dir, float speed)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f) return;
        var p = transform.position + dir.normalized * speed * Time.deltaTime;
        int mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 8f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (!h.transform.IsChildOf(transform)) { p.y = h.point.y; break; }
        transform.position = p;
        Face(dir);
    }

    void Face(Vector3 d)
    {
        d.y = 0;
        if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8f);
    }

    void Animate()
    {
        var mv = transform.position - lastPos; mv.y = 0;
        if (animator && Time.deltaTime > 0) animator.SetFloat("Speed", mv.magnitude / Time.deltaTime);
        lastPos = transform.position;
    }
}
