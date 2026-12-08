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

    [Header("References")]
    public Transform cameraTransform;
    public AudioClip bigLandingSound;
    public AudioClip jumpSound;

    public bool InputLocked { get; set; }
    public bool IsGrounded => controller.isGrounded;
    public float Speed01 { get; private set; }
    public Vector3 Velocity => horizontalVelocity + Vector3.up * verticalVelocity;

    /// <summary>Raised when landing; the value is the fall speed.</summary>
    public event Action<float> Landed;

    /// <summary>Extra velocity from the world (fans, wind, conveyors). Reset every frame by the caller.</summary>
    [NonSerialized] public Vector3 externalVelocity;

    CharacterController controller;
    SizeDevice size;
    AudioSource audioSource;
    Vector3 horizontalVelocity;
    float verticalVelocity;
    float lastGrounded = -1f, lastJumpPressed = -1f;
    bool wasGrounded;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        size = GetComponent<SizeDevice>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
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

        // Smooth acceleration toward the target speed (less control in the air).
        bool grounded = controller.isGrounded;
        if (grounded) lastGrounded = Time.time;
        float targetSpeed = sprint ? tune.sprintSpeed : tune.walkSpeed;
        float accel = acceleration * (grounded ? 1f : airControl);
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, moveDir * targetSpeed, accel * targetSpeed * 0.35f * Time.deltaTime);
        Speed01 = horizontalVelocity.magnitude / Mathf.Max(0.01f, tune.sprintSpeed);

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

        controller.Move((horizontalVelocity + externalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        externalVelocity = Vector3.zero;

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
