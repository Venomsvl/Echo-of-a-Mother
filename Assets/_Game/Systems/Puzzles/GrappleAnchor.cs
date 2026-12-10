using System.Collections.Generic;
using UnityEngine;

/// <summary>A glowing hook the Grapple Glove can pull Clara up to. She lands on <see cref="landAt"/> (or just under the hook).</summary>
public class GrappleAnchor : MonoBehaviour
{
    public static readonly List<GrappleAnchor> All = new List<GrappleAnchor>();
    public Transform landAt;
    public float pullSpeed = 15f;
    public AudioClip sound;
    public Transform glow;

    public Vector3 LandPoint => landAt ? landAt.position : transform.position + Vector3.down * 1.5f;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        if (!glow) return;
        // Pulses when Clara could grapple to it, brighter when it's the one she's aiming at.
        bool usable = ToolBelt.Has(Tool.Grapple);
        bool aimed = ToolBelt.I && ToolBelt.I.current == Tool.Grapple && ToolBelt.I.Target == this;
        float s = usable ? (aimed ? 1.35f + Mathf.Sin(Time.time * 10f) * 0.12f : 1f + Mathf.Sin(Time.time * 3f) * 0.08f) : 0.8f;
        glow.localScale = Vector3.one * s;
    }
}
