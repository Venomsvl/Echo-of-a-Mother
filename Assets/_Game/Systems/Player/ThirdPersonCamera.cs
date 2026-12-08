using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Orbiting follow camera. Mouse / right stick to look.
/// Pulls in when something is between the camera and the player so it doesn't clip through walls.
/// Follows the size device: close and low when Small, pulled back when Big (GDD size feedback).
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 0.8f, 0f);

    [Header("Distance per size (Small / Normal / Big)")]
    public float distance = 4f;
    public float smallDistance = 1.0f;
    public float bigDistance = 8.5f;
    public float distanceSmoothing = 6f;
    public float minDistance = 0.3f;
    public float collisionRadius = 0.2f;
    public LayerMask collisionMask = ~0;

    [Header("Look")]
    public float mouseSensitivity = 0.12f;
    public float stickSensitivity = 160f; // degrees per second
    public float minPitch = -30f;
    public float maxPitch = 70f;
    public float followSmoothing = 12f;

    [Header("State")]
    public bool lookLocked;

    float yaw;
    float pitch = 15f;
    float currentDistance;
    float currentScale = 1f;
    Vector3 smoothedPivot;
    SizeDevice size;

    void Start()
    {
        yaw = transform.eulerAngles.y;
        currentDistance = distance;
        if (target != null)
        {
            smoothedPivot = target.position + targetOffset;
            size = target.GetComponent<SizeDevice>();
        }
        collisionMask &= ~LayerMask.GetMask("Player", "Tiny", "CameraIgnore");
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void SnapBehindTarget()
    {
        if (target == null) return;
        yaw = target.eulerAngles.y;
        smoothedPivot = target.position + targetOffset * currentScale;
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (!lookLocked)
        {
            // Mouse gives a per-frame delta; a stick gives a rate, so scale it by time.
            Vector2 raw = GameInput.Look.ReadValue<Vector2>();
            bool fromStick = GameInput.Look.activeControl?.device is Gamepad;
            Vector2 look = fromStick ? raw * stickSensitivity * Time.deltaTime : raw * mouseSensitivity;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
        }

        // Size-aware distance and pivot height.
        float scale = target.localScale.y;
        currentScale = Mathf.Lerp(currentScale, scale, 1f - Mathf.Exp(-distanceSmoothing * Time.deltaTime));
        float wanted = size == null ? distance
            : size.Size == PlayerSize.Small ? smallDistance : size.Size == PlayerSize.Big ? bigDistance : distance;
        currentDistance = Mathf.Lerp(currentDistance, wanted, 1f - Mathf.Exp(-distanceSmoothing * Time.deltaTime));

        Vector3 pivot = target.position + targetOffset * currentScale;
        smoothedPivot = Vector3.Lerp(smoothedPivot, pivot, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rot * Vector3.back;

        // Keep the camera in front of any wall between it and the player.
        float dist = currentDistance;
        float radius = collisionRadius * Mathf.Clamp(currentScale, 0.3f, 1.5f);
        if (Physics.SphereCast(smoothedPivot, radius, back, out RaycastHit hit, currentDistance,
                               collisionMask, QueryTriggerInteraction.Ignore)
            && !hit.transform.IsChildOf(target))
            dist = Mathf.Max(minDistance * currentScale, hit.distance);

        Vector3 shake = CameraShake.Offset(Time.deltaTime) * Mathf.Max(0.3f, currentScale);
        transform.SetPositionAndRotation(smoothedPivot + back * dist + shake, rot);
        var cam = GetComponent<Camera>();
        if (cam) cam.nearClipPlane = Mathf.Clamp(0.02f * currentScale, 0.01f, 0.1f);
    }
}
