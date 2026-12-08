using UnityEngine;

/// <summary>Copies another transform's pose every frame (used for lab-coat sleeves that toggle with the coat but move with the arm).</summary>
public class FollowTransform : MonoBehaviour
{
    public Transform target;
    Vector3 localPos;
    Quaternion localRot;
    Vector3 localScale;

    void Start()
    {
        if (!target) return;
        localPos = target.InverseTransformPoint(transform.position);
        localRot = Quaternion.Inverse(target.rotation) * transform.rotation;
        localScale = transform.localScale;
    }

    void LateUpdate()
    {
        if (!target) return;
        transform.SetPositionAndRotation(target.TransformPoint(localPos), target.rotation * localRot);
    }
}
