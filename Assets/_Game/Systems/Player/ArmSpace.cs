using UnityEngine;

/// <summary>
/// Gives the arms room around a bulky outfit. The shared humanoid animations were made for a slim
/// body, so with Clara's padded jacket the hanging arms would sink into her torso. After the
/// Animator runs, each upper arm is swung outward by a few degrees (only while it hangs down, so
/// raised or reaching arms are left alone), and the forearm is turned back so the hand stays natural.
/// </summary>
[DefaultExecutionOrder(990)]
public class ArmSpace : MonoBehaviour
{
    [Range(0f, 40f)] public float upperArmOut = 16f;
    [Range(0f, 30f)] public float forearmBack = 6f;

    Animator anim;
    Transform chest, lUp, rUp, lLow, rLow, lHand, rHand;

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        if (!anim || !anim.isHuman) { enabled = false; return; }
        chest = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine);
        lUp = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); rUp = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
        lLow = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm); rLow = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        lHand = anim.GetBoneTransform(HumanBodyBones.LeftHand); rHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        if (!chest || !lUp || !rUp || !lLow || !rLow) enabled = false;
    }

    void LateUpdate()
    {
        Spread(lUp, lLow, lHand);
        Spread(rUp, rLow, rHand);
    }

    void Spread(Transform up, Transform low, Transform hand)
    {
        var armDir = (low.position - up.position).normalized;
        float hanging = Mathf.Clamp01(Vector3.Dot(armDir, Vector3.down) * 1.4f - 0.2f);
        if (hanging <= 0f) return;
        var side = transform.right * Mathf.Sign(Vector3.Dot(up.position - chest.position, transform.right));
        var axis = Vector3.Cross(armDir, side);
        if (axis.sqrMagnitude < 1e-6f) return;
        up.rotation = Quaternion.AngleAxis(upperArmOut * hanging, axis.normalized) * up.rotation;
        if (hand && forearmBack > 0f)
        {
            var foreDir = (hand.position - low.position).normalized;
            var back = Vector3.Cross(foreDir, -side);
            if (back.sqrMagnitude > 1e-6f) low.rotation = Quaternion.AngleAxis(forearmBack * hanging, back.normalized) * low.rotation;
        }
    }
}
