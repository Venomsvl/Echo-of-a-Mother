using UnityEngine;

/// <summary>
/// The Tinies: little people who never hurt Clara. They wander around their home spot,
/// flee from Big Clara, ignore Normal Clara, and crowd curiously around Small Clara.
/// Drives an Animator "Speed"-style float if the model has one, or ProceduralAnimator.
/// </summary>
public class Tiny : MonoBehaviour
{
    public float wanderRadius = 3f;
    public float walkSpeed = 0.5f;
    public float runSpeed = 1.6f;
    public float noticeDistance = 5f;
    public AudioClip chatter;

    Vector3 home, target;
    float retarget;
    Animator animator;
    int speedHash;
    bool hasSpeed;
    ProceduralAnimator proc;
    SizeDevice player;
    AudioSource voice;
    float chatterTimer;

    void Start()
    {
        home = transform.position;
        target = home;
        animator = GetComponentInChildren<Animator>();
        if (animator)
        {
            foreach (var p in animator.parameters)
                if (p.type == AnimatorControllerParameterType.Float && (p.name.ToLower().Contains("speed") || p.name.ToLower().Contains("move")))
                { speedHash = p.nameHash; hasSpeed = true; break; }
        }
        proc = GetComponentInChildren<ProceduralAnimator>();
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1f; voice.maxDistance = 8f; voice.volume = 0.5f; voice.pitch = Random.Range(1.2f, 1.6f);
        chatterTimer = Random.Range(2f, 8f);
    }

    void Update()
    {
        if (!player) player = FindAnyObjectByType<SizeDevice>();
        float speed = walkSpeed;
        if (player)
        {
            var away = transform.position - player.transform.position; away.y = 0;
            float d = away.magnitude;
            if (player.Size == PlayerSize.Big && d < noticeDistance * 1.6f)
            {
                target = transform.position + away.normalized * 3f;
                speed = runSpeed;
            }
            else if (player.Size == PlayerSize.Small && d < noticeDistance)
            {
                target = player.transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * 0.6f;
                speed = d > 0.9f ? walkSpeed * 1.4f : 0f;
            }
            else
            {
                retarget -= Time.deltaTime;
                if (retarget <= 0f)
                {
                    var r = Random.insideUnitCircle * wanderRadius;
                    target = home + new Vector3(r.x, 0, r.y);
                    retarget = Random.Range(2f, 5f);
                }
            }
        }

        var to = target - transform.position; to.y = 0;
        float moving = 0f;
        if (to.magnitude > 0.15f && speed > 0f)
        {
            var step = to.normalized * speed * Time.deltaTime;
            var next = transform.position + step;
            // Stay on the ground: follow whatever is below.
            if (Physics.Raycast(next + Vector3.up * 0.5f, Vector3.down, out var hit, 2f, ~LayerMask.GetMask("Player", "Tiny"), QueryTriggerInteraction.Ignore))
                next.y = hit.point.y;
            transform.position = next;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 8f);
            moving = speed / runSpeed;
        }
        if (hasSpeed) animator.SetFloat(speedHash, moving * 2f);
        if (proc) proc.externalSpeed01 = moving;

        chatterTimer -= Time.deltaTime;
        if (chatterTimer <= 0f && chatter)
        {
            voice.PlayOneShot(chatter);
            chatterTimer = Random.Range(4f, 10f);
        }
    }
}
