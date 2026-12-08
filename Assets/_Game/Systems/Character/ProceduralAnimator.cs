using UnityEngine;

/// <summary>
/// Lightweight procedural animation for the stylized characters (no rig needed):
/// walk/run cycle with arm and leg swing, body bob, idle breathing, a lean into turns,
/// and an airborne pose. Reads speed from PlayerController, or from "externalSpeed" for NPCs.
/// </summary>
public class ProceduralAnimator : MonoBehaviour
{
    public Transform body, head, armL, armR, legL, legR;
    public float stepRate = 9f;
    public float swing = 38f;
    public float bob = 0.035f;

    [Header("NPC use")]
    public float externalSpeed01 = -1f;
    public bool externalGrounded = true;

    PlayerController player;
    float phase, smoothSpeed;
    Vector3 bodyBase;
    Quaternion lastRotation;
    float lean;

    void Start()
    {
        player = GetComponentInParent<PlayerController>();
        if (body) bodyBase = body.localPosition;
        lastRotation = transform.rotation;
    }

    void LateUpdate()
    {
        float speed = externalSpeed01 >= 0f ? externalSpeed01 : player ? player.Speed01 : 0f;
        bool grounded = externalSpeed01 >= 0f ? externalGrounded : player == null || player.IsGrounded;
        smoothSpeed = Mathf.Lerp(smoothSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
        phase += Time.deltaTime * stepRate * Mathf.Lerp(0.6f, 1.3f, smoothSpeed) * (smoothSpeed > 0.02f ? 1f : 0f);

        float s = Mathf.Sin(phase);
        float amount = Mathf.Clamp01(smoothSpeed * 1.6f);

        // Turning lean.
        float yawDelta = Mathf.DeltaAngle(lastRotation.eulerAngles.y, transform.eulerAngles.y);
        lastRotation = transform.rotation;
        lean = Mathf.Lerp(lean, Mathf.Clamp(-yawDelta * 1.2f, -12f, 12f) * amount, 1f - Mathf.Exp(-8f * Time.deltaTime));

        if (grounded)
        {
            Swing(legL, s * swing * amount, 0f);
            Swing(legR, -s * swing * amount, 0f);
            Swing(armL, -s * swing * 0.8f * amount, 6f);
            Swing(armR, s * swing * 0.8f * amount, -6f);
            float breathe = Mathf.Sin(Time.time * 2.2f) * 0.006f * (1f - amount);
            if (body)
            {
                body.localPosition = bodyBase + Vector3.up * (Mathf.Abs(Mathf.Cos(phase)) * bob * amount + breathe);
                body.localRotation = Quaternion.Euler(6f * amount, 0f, lean);
            }
        }
        else
        {
            // Airborne: legs tucked, arms up.
            Swing(legL, -25f, 0f);
            Swing(legR, 10f, 0f);
            Swing(armL, -150f, 25f);
            Swing(armR, -150f, -25f);
            if (body) { body.localPosition = bodyBase; body.localRotation = Quaternion.Euler(-4f, 0f, lean); }
        }
        if (head) head.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 2f * (1f - amount), 0f, 0f);
    }

    void Swing(Transform t, float x, float z)
    {
        if (!t) return;
        var target = Quaternion.Euler(x, 0f, z);
        t.localRotation = Quaternion.Slerp(t.localRotation, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
    }
}
