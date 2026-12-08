using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Simple orbiting follow camera. Mouse / right stick to look.
/// Pulls in when something is between the camera and the player so it doesn't clip through walls.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 0.8f, 0f);

    [Header("Distance")]
    public float distance = 4f;
    public float minDistance = 0.5f;
    public float collisionRadius = 0.2f;
    public LayerMask collisionMask = ~0;

    [Header("Look")]
    public float mouseSensitivity = 0.15f;
    public float stickSensitivity = 120f; // degrees per second
    public float minPitch = -30f;
    public float maxPitch = 70f;
    public float followSmoothing = 12f;

    float yaw;
    float pitch = 15f;
    Vector3 smoothedPivot;

    void Start()
    {
        yaw = transform.eulerAngles.y;
        if (target != null) smoothedPivot = target.position + targetOffset;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Mouse gives a per-frame delta; a stick gives a rate, so scale it by time.
        Vector2 raw = GameInput.Look.ReadValue<Vector2>();
        bool fromStick = GameInput.Look.activeControl?.device is Gamepad;
        Vector2 look = fromStick ? raw * stickSensitivity * Time.deltaTime : raw * mouseSensitivity;
        if (GameInput.Pause.WasPressedThisFrame())
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);

        Vector3 pivot = target.position + targetOffset;
        smoothedPivot = Vector3.Lerp(smoothedPivot, pivot, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rot * Vector3.back;

        // Keep the camera in front of any wall between it and the player.
        float dist = distance;
        if (Physics.SphereCast(smoothedPivot, collisionRadius, back, out RaycastHit hit, distance,
                               collisionMask, QueryTriggerInteraction.Ignore)
            && !hit.transform.IsChildOf(target))
            dist = Mathf.Max(minDistance, hit.distance);

        transform.SetPositionAndRotation(smoothedPivot + back * dist, rot);
    }
}
