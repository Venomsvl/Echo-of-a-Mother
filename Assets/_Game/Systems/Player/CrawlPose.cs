using UnityEngine;

/// <summary>
/// Procedural hands-and-knees crawl for any humanoid rig. Runs after the Animator each frame and,
/// while PlayerController.Crawling is on, bends the skeleton into a crawl: hips lowered to knee
/// height, torso tipped forward, head up, thighs and arms reaching down to the floor and swinging
/// in a diagonal gait (left arm with right leg). Blends in and out smoothly.
/// No extra animation clips needed, so it works on the rigged Woman_01 Clara and any other model.
/// </summary>
[DefaultExecutionOrder(1000)]
public class CrawlPose : MonoBehaviour
{
    [Range(0f, 0.6f)] public float stride = 0.32f;
    public float blendSpeed = 5f;

    Animator anim;
    PlayerController player;
    float w;
    Transform hips, neck, head;
    Transform lUp, lLo, lFoot, lToe, rUp, rLo, rFoot, rToe;
    Transform lArm, lFore, lHand, lMid, rArm, rFore, rHand, rMid;

    void Start()
    {
        anim = GetComponent<Animator>();
        player = GetComponentInParent<PlayerController>();
        if (!anim || !anim.isHuman || !player) { enabled = false; return; }
        Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
        hips = B(HumanBodyBones.Hips); neck = B(HumanBodyBones.Neck) ?? B(HumanBodyBones.Head); head = B(HumanBodyBones.Head);
        lUp = B(HumanBodyBones.LeftUpperLeg); lLo = B(HumanBodyBones.LeftLowerLeg); lFoot = B(HumanBodyBones.LeftFoot); lToe = B(HumanBodyBones.LeftToes);
        rUp = B(HumanBodyBones.RightUpperLeg); rLo = B(HumanBodyBones.RightLowerLeg); rFoot = B(HumanBodyBones.RightFoot); rToe = B(HumanBodyBones.RightToes);
        lArm = B(HumanBodyBones.LeftUpperArm); lFore = B(HumanBodyBones.LeftLowerArm); lHand = B(HumanBodyBones.LeftHand); lMid = B(HumanBodyBones.LeftMiddleProximal);
        rArm = B(HumanBodyBones.RightUpperArm); rFore = B(HumanBodyBones.RightLowerArm); rHand = B(HumanBodyBones.RightHand); rMid = B(HumanBodyBones.RightMiddleProximal);
    }

    void LateUpdate()
    {
        w = Mathf.MoveTowards(w, player.Crawling ? 1f : 0f, Time.deltaTime * blendSpeed);
        if (w <= 0.001f || !hips || !lUp || !rUp || !lArm || !rArm) return;

        var root = player.transform;
        Vector3 up = root.up, fwd = root.forward;
        float ph = player.CrawlPhase;

        float thigh = Vector3.Distance(lUp.position, lLo.position);
        float armLen = Vector3.Distance(lArm.position, lFore.position) + Vector3.Distance(lFore.position, lHand.position);
        float torso = Mathf.Max(0.01f, Vector3.Distance(hips.position, neck.position));

        // Body: hips at knee height, torso tipped so the shoulders sit about an arm's length up.
        float hipH = thigh * 0.98f;
        float shoulderH = armLen * 0.95f;
        float sinT = Mathf.Clamp((shoulderH - hipH) / torso, -0.4f, 0.6f);
        Vector3 spineDir = (fwd * Mathf.Sqrt(1f - sinT * sinT) + up * sinT).normalized;
        float bob = Mathf.Abs(Mathf.Sin(ph)) * thigh * 0.03f;
        hips.position = Vector3.Lerp(hips.position, root.position + up * (hipH + bob), w);
        Aim(hips, neck, spineDir);
        if (head && neck != head) Aim(neck, head, (spineDir * 0.55f + up * 0.85f).normalized); // look ahead, not at the floor

        // Legs: thighs down to the floor, shins lying back along it, swinging opposite each other.
        Leg(lUp, lLo, lFoot, lToe, Mathf.Sin(ph), up, fwd);
        Leg(rUp, rLo, rFoot, rToe, Mathf.Sin(ph + Mathf.PI), up, fwd);
        // Arms: down to the floor in front of the shoulders, diagonal to the legs.
        Arm(lArm, lFore, lHand, lMid, Mathf.Sin(ph + Mathf.PI), up, fwd);
        Arm(rArm, rFore, rHand, rMid, Mathf.Sin(ph), up, fwd);
    }

    void Leg(Transform upper, Transform lower, Transform foot, Transform toe, float swing, Vector3 up, Vector3 fwd)
    {
        Aim(upper, lower, (-up + fwd * (0.12f + stride * swing)).normalized);
        Aim(lower, foot, (-fwd + up * 0.06f).normalized);
        if (toe) Aim(foot, toe, (-fwd - up * 0.35f).normalized);
    }

    void Arm(Transform upper, Transform fore, Transform hand, Transform mid, float swing, Vector3 up, Vector3 fwd)
    {
        Aim(upper, fore, (-up + fwd * (0.18f + stride * 0.8f * swing)).normalized);
        Aim(fore, hand, (-up + fwd * (0.08f + stride * 0.5f * swing)).normalized);
        if (mid) Aim(hand, mid, (fwd - up * 0.25f).normalized);
    }

    /// <summary>Rotate a bone so the direction to its child points along dir (blended by w).</summary>
    void Aim(Transform bone, Transform child, Vector3 dir)
    {
        if (!bone || !child) return;
        var cur = child.position - bone.position;
        if (cur.sqrMagnitude < 1e-10f) return;
        var target = Quaternion.FromToRotation(cur, dir) * bone.rotation;
        bone.rotation = Quaternion.Slerp(bone.rotation, target, w);
    }
}
