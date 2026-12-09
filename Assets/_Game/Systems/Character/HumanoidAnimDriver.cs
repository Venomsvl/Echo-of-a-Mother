using UnityEngine;

/// <summary>
/// Feeds the Starter Assets third-person animator (Speed, MotionSpeed, Grounded, Jump, FreeFall)
/// from PlayerController, or from a simple "external" speed for NPCs (Tinies, Adam, the Shadow).
/// Also receives the clips' footstep/landing animation events and plays sounds for them.
/// </summary>
public class HumanoidAnimDriver : MonoBehaviour
{
    public AudioClip[] footsteps;
    public AudioClip landSound;
    [Range(0, 1)] public float footstepVolume = 0.35f;

    [Header("NPC use (ignored when a PlayerController is found)")]
    public float externalSpeed = 0f;   // metres per second in the character's own scale
    public bool externalGrounded = true;

    Animator animator;
    PlayerController player;
    AudioSource source;
    Vector3 lastPos;
    float speedSmooth;
    bool wasGrounded = true;
    static readonly int Speed = Animator.StringToHash("Speed");
    static readonly int MotionSpeed = Animator.StringToHash("MotionSpeed");
    static readonly int Grounded = Animator.StringToHash("Grounded");
    static readonly int Jump = Animator.StringToHash("Jump");
    static readonly int FreeFall = Animator.StringToHash("FreeFall");

    void Start()
    {
        animator = GetComponent<Animator>();
        player = GetComponentInParent<PlayerController>();
        source = gameObject.AddComponent<AudioSource>();
        source.spatialBlend = 0.7f; source.minDistance = 2f; source.maxDistance = 20f;
        lastPos = transform.position;
        if (animator) animator.applyRootMotion = false;
    }

    void Update()
    {
        if (!animator) return;
        float scale = Mathf.Max(0.05f, transform.lossyScale.y);
        float speed;
        bool grounded;
        if (player)
        {
            var v = player.Velocity; v.y = 0;
            speed = player.Crawling ? 0f : v.magnitude / scale; // the crawl pose does the limbs
            grounded = player.IsGrounded;
            float vy = player.Velocity.y;
            if (wasGrounded && !grounded && vy > 0.5f) animator.SetTrigger(Jump);
            animator.SetBool(FreeFall, !grounded && vy < -1f);
        }
        else
        {
            var delta = (transform.position - lastPos) / Mathf.Max(Time.deltaTime, 0.0001f);
            delta.y = 0;
            speed = Mathf.Max(externalSpeed, delta.magnitude / scale);
            grounded = externalGrounded;
            animator.SetBool(FreeFall, false);
        }
        lastPos = transform.position;
        // Starter Assets blend tree: 0 idle, 2 walk, 5.3+ run. Map Clara's walk (3) to 2 and sprint (5.5) to 6.
        float target = speed < 3f ? speed * (2f / 3f) : Mathf.Lerp(2f, 6f, Mathf.InverseLerp(3f, 5.5f, speed));
        speedSmooth = Mathf.Lerp(speedSmooth, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
        animator.SetFloat(Speed, speedSmooth);
        animator.SetFloat(MotionSpeed, 1f);
        animator.SetBool(Grounded, grounded);
        if (grounded) animator.ResetTrigger(Jump);
        wasGrounded = grounded;
    }

    // Animation events from the Starter Assets clips.
    void OnFootstep(AnimationEvent e)
    {
        if (e.animatorClipInfo.weight < 0.5f || footsteps == null || footsteps.Length == 0) return;
        source.PlayOneShot(footsteps[Random.Range(0, footsteps.Length)], footstepVolume * Mathf.Clamp(transform.lossyScale.y, 0.3f, 1.5f));
    }

    void OnLand(AnimationEvent e)
    {
        if (e.animatorClipInfo.weight < 0.5f || !landSound) return;
        source.PlayOneShot(landSound, footstepVolume);
    }
}
