using System;
using UnityEngine;

/// <summary>
/// Clara's third-person movement on a CharacterController, using the shared GameInput actions
/// (Keyboard&Mouse and Gamepad: Xbox, PS4, PS5). Movement is relative to the camera.
/// Speeds and jump height change with the size device: Small is slow and floaty,
/// Big is heavy and can jump up 2.5 m ledges (GDD size rules).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Serializable]
    public struct SizeTuning
    {
        public float walkSpeed, sprintSpeed, jumpHeight, gravity;
    }

    [Header("Per size (Small / Normal / Big)")]
    public SizeTuning small = new SizeTuning { walkSpeed = 1.6f, sprintSpeed = 2.8f, jumpHeight = 0.55f, gravity = -14f };
    public SizeTuning normal = new SizeTuning { walkSpeed = 3f, sprintSpeed = 5.5f, jumpHeight = 1.2f, gravity = -22f };
    public SizeTuning big = new SizeTuning { walkSpeed = 4.2f, sprintSpeed = 6.5f, jumpHeight = 2.9f, gravity = -30f };

    [Header("Feel")]
    public float acceleration = 14f;
    public float airControl = 0.5f;
    public float turnSpeed = 720f;
    public float coyoteTime = 0.12f;
    public float jumpBuffer = 0.12f;

    [Header("Crawl (C / B / Circle, or automatic in low gaps)")]
    public float crawlHeight = 0.8f;        // CharacterController height while crawling (unscaled)
    public float crawlSpeedFactor = 0.42f;

    [Header("References")]
    public Transform cameraTransform;
    public AudioClip bigLandingSound;
    public AudioClip jumpSound;

    public bool InputLocked { get; set; }
    /// <summary>Drop into a crawl automatically at low openings (off in the flat, where every table would trigger it).</summary>
    public static bool AutoCrawl = true;
    public bool Crawling { get; private set; }
    /// <summary>Gait cycle for the crawl pose (advances with distance crawled).</summary>
    public float CrawlPhase { get; private set; }
    public bool IsGrounded => controller.isGrounded;
    public float Speed01 { get; private set; }
    public Vector3 Velocity => horizontalVelocity + Vector3.up * verticalVelocity;

    /// <summary>Raised when landing; the value is the fall speed.</summary>
    public event Action<float> Landed;

    /// <summary>Extra velocity from the world (fans, wind, conveyors). Reset every frame by the caller.</summary>
    [NonSerialized] public Vector3 externalVelocity;
    /// <summary>No gravity or own movement this frame (being pulled by the grapple). Reset every frame.</summary>
    [NonSerialized] public bool suspended;

    CharacterController controller;
    SizeDevice size;
    AudioSource audioSource;
    Vector3 horizontalVelocity;
    float verticalVelocity;
    float lastGrounded = -1f, lastJumpPressed = -1f;
    bool wasGrounded;
    float standHeight; Vector3 standCenter;
    bool autoCrawl; float clearTime;
    int mask;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        size = GetComponent<SizeDevice>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (!GetComponent<PlayerHealth>()) gameObject.AddComponent<PlayerHealth>();
        if (!GetComponent<ToolBelt>()) gameObject.AddComponent<ToolBelt>();
        standHeight = controller.height;
        baseStepOffset = controller.stepOffset;
        standCenter = controller.center;
        mask = ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore", "Ignore Raycast");
    }

    float baseStepOffset;

    void SetCrawl(bool on, bool auto = false)
    {
        Crawling = on;
        autoCrawl = on && auto;
        clearTime = 0f;
        controller.height = on ? crawlHeight : standHeight;
        controller.center = on ? new Vector3(standCenter.x, crawlHeight * 0.5f + (standCenter.y - standHeight * 0.5f), standCenter.z) : standCenter;
    }

    /// <summary>Is there room to stand up here?</summary>
    public bool CanStand()
    {
        float sc = transform.lossyScale.y;
        float r = controller.radius * sc * 0.9f;
        var p = transform.position;
        return !Physics.CheckCapsule(p + Vector3.up * (r + 0.05f * sc), p + Vector3.up * (standHeight * sc - r), r, mask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>A low opening ahead: blocked at chest/head height, clear at crawl height.</summary>
    bool LowGapAhead(Vector3 dir)
    {
        float sc = transform.lossyScale.y;
        var p = transform.position;
        float reach = (controller.radius + 0.45f) * sc;
        bool high = Physics.Raycast(p + Vector3.up * standHeight * 0.58f * sc, dir, reach, mask, QueryTriggerInteraction.Ignore)
                 && Physics.Raycast(p + Vector3.up * standHeight * 0.75f * sc, dir, reach, mask, QueryTriggerInteraction.Ignore);
        bool lowFree = !Physics.Raycast(p + Vector3.up * crawlHeight * 0.45f * sc, dir, reach + 0.3f * sc, mask, QueryTriggerInteraction.Ignore);
        return high && lowFree;
    }

    SizeTuning Tuning => size == null ? normal : size.Size == PlayerSize.Small ? small : size.Size == PlayerSize.Big ? big : normal;

    void Update()
    {
        var tune = Tuning;
        Vector2 moveInput = InputLocked ? Vector2.zero : Vector2.ClampMagnitude(GameInput.Move.ReadValue<Vector2>(), 1f);
        bool sprint = !InputLocked && GameInput.Sprint.IsPressed();
        if (!InputLocked && GameInput.Jump.WasPressedThisFrame()) lastJumpPressed = Time.time;

        // Camera-relative direction on the ground plane.
        Vector3 forward = Vector3.forward, right = Vector3.right;
        if (cameraTransform != null)
        {
            forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        }
        Vector3 moveDir = forward * moveInput.y + right * moveInput.x;

        // Crawling: toggle with the Crawl button, drop down automatically at low openings,
        // and stand back up once there's room (only automatically if the crawl was automatic).
        bool groundedNow = controller.isGrounded;
        if (!InputLocked && GameInput.Crawl.WasPressedThisFrame())
        {
            if (!Crawling) { if (groundedNow) SetCrawl(true); }
            else if (CanStand()) SetCrawl(false);
            else GameHUD.Hint("Not enough room to stand up here.", 2f);
        }
        if (AutoCrawl && !Crawling && groundedNow && moveDir.sqrMagnitude > 0.04f && LowGapAhead(moveDir.normalized)) SetCrawl(true, true);
        if (Crawling && autoCrawl)
        {
            clearTime = CanStand() ? clearTime + Time.deltaTime : 0f;
            if (clearTime > 0.35f) SetCrawl(false);
        }
        if (Crawling)
        {
            sprint = false;
            if (lastJumpPressed > 0f && CanStand()) SetCrawl(false); // jump = stand up
            lastJumpPressed = -1f;
        }

        // Smooth acceleration toward the target speed (less control in the air).
        bool grounded = controller.isGrounded;
        if (grounded) lastGrounded = Time.time;
        float targetSpeed = (sprint ? tune.sprintSpeed : tune.walkSpeed) * (Crawling ? crawlSpeedFactor : 1f);
        float accel = acceleration * (grounded ? 1f : airControl);
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, moveDir * targetSpeed, accel * targetSpeed * 0.35f * Time.deltaTime);
        Speed01 = horizontalVelocity.magnitude / Mathf.Max(0.01f, tune.sprintSpeed);
        CrawlPhase += horizontalVelocity.magnitude / Mathf.Max(0.05f, transform.lossyScale.y) * Time.deltaTime * 5.5f;

        // Turn toward the direction of movement.
        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion target = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // Gravity and jump, with coyote time and jump buffering for a forgiving feel.
        if (grounded && verticalVelocity < 0f) verticalVelocity = -2f;
        bool canJump = Time.time - lastGrounded <= coyoteTime;
        if (canJump && Time.time - lastJumpPressed <= jumpBuffer)
        {
            verticalVelocity = Mathf.Sqrt(tune.jumpHeight * -2f * tune.gravity);
            lastJumpPressed = -1f;
            lastGrounded = -1f;
            if (jumpSound) audioSource.PlayOneShot(jumpSound, 0.5f);
        }
        float fallSpeed = -verticalVelocity;
        verticalVelocity += tune.gravity * Time.deltaTime;

        // The step-up height doesn't scale with the transform, so a shrunken Clara would "step up" by
        // her full-size amount and bump into low ceilings (like a vent opening). Keep it in proportion.
        float sc = transform.lossyScale.y;
        controller.stepOffset = Mathf.Min(baseStepOffset * sc, controller.height * sc * 0.3f);
        if (suspended) { horizontalVelocity = Vector3.zero; verticalVelocity = 0f; }
        controller.Move((horizontalVelocity + externalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        externalVelocity = Vector3.zero;
        suspended = false;

        // Landing feedback.
        if (!wasGrounded && controller.isGrounded && fallSpeed > 3f)
        {
            Landed?.Invoke(fallSpeed);
            if (size != null && size.Size == PlayerSize.Big)
            {
                Rumble.BigLanding();
                CameraShake.Add(0.35f);
                if (bigLandingSound) audioSource.PlayOneShot(bigLandingSound, 0.8f);
                DustPuff.Spawn(transform.position, transform.localScale.y);
            }
        }
        wasGrounded = controller.isGrounded;
    }

    /// <summary>Snap to a point (checkpoints, teleports).</summary>
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
    }

    /// <summary>Launch upward or sideways (bounce pads, grapple release).</summary>
    public void AddImpulse(Vector3 v)
    {
        horizontalVelocity += new Vector3(v.x, 0f, v.z);
        verticalVelocity = Mathf.Max(verticalVelocity, v.y);
    }
}
