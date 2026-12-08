using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person movement on a CharacterController, using the new Input System.
/// WASD / left stick = move, Shift / left stick press = sprint, Space / South button = jump.
/// Movement is relative to the camera.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 6f;
    public float acceleration = 12f;
    public float turnSpeed = 720f; // degrees per second

    [Header("Jump & Gravity")]
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("References")]
    public Transform cameraTransform;

    CharacterController controller;
    Vector3 horizontalVelocity;
    float verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        Vector2 moveInput = ReadMove();
        bool sprint = (Keyboard.current?.leftShiftKey.isPressed ?? false)
                      || (Gamepad.current?.leftStickButton.isPressed ?? false);
        bool jump = (Keyboard.current?.spaceKey.wasPressedThisFrame ?? false)
                    || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false);

        // Camera-relative direction on the ground plane.
        Vector3 forward = Vector3.forward, right = Vector3.right;
        if (cameraTransform != null)
        {
            forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        }
        Vector3 moveDir = forward * moveInput.y + right * moveInput.x;
        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

        // Smooth acceleration toward the target speed.
        float targetSpeed = sprint ? sprintSpeed : walkSpeed;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, moveDir * targetSpeed,
                                                 acceleration * Time.deltaTime);

        // Rotate toward the direction of movement.
        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion target = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // Gravity and jump.
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // keeps the controller snapped to the ground
        if (controller.isGrounded && jump)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalVelocity += gravity * Time.deltaTime;

        controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    static Vector2 ReadMove()
    {
        Vector2 v = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed) v.y += 1;
            if (kb.sKey.isPressed) v.y -= 1;
            if (kb.dKey.isPressed) v.x += 1;
            if (kb.aKey.isPressed) v.x -= 1;
        }
        if (Gamepad.current != null)
            v += Gamepad.current.leftStick.ReadValue();
        return Vector2.ClampMagnitude(v, 1f);
    }
}
