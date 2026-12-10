using System.Collections;
using UnityEngine;

/// <summary>
/// A door in the lab wall that leads outside. Locked (red) until it becomes the current objective,
/// then its two halves slide apart (green). Walking into it fades out and puts Clara outside.
/// </summary>
public class AirlockDoor : Objective
{
    public Transform leftHalf, rightHalf;
    public Renderer lamp;
    public Transform outside;          // where she steps out
    public float slide = 1.1f;
    public AudioClip openSound;
    bool open, going;

    public override Vector3 MarkerPosition => transform.position + Vector3.up * 1.2f;

    void Start() => SetLamp(new Color(1f, 0.15f, 0.1f));

    public override void BeginObjective()
    {
        base.BeginObjective();
        StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        OneShot(transform.position, openSound);
        SetLamp(new Color(0.2f, 1f, 0.4f));
        Vector3 l0 = leftHalf ? leftHalf.localPosition : Vector3.zero, r0 = rightHalf ? rightHalf.localPosition : Vector3.zero;
        for (float t = 0; t < 1.2f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0, 1, t / 1.2f);
            if (leftHalf) leftHalf.localPosition = l0 + Vector3.left * slide * k;
            if (rightHalf) rightHalf.localPosition = r0 + Vector3.right * slide * k;
            yield return null;
        }
        open = true;
    }

    void Update()
    {
        if (!open || going || Done || !Player || Player.InputLocked) return;
        var lp = transform.InverseTransformPoint(Player.transform.position);
        if (Mathf.Abs(lp.x) < 1.3f && lp.z > -0.8f && lp.z < 1.0f && lp.y > -1f && lp.y < 2.5f) StartCoroutine(GoOutside());
    }

    IEnumerator GoOutside()
    {
        going = true;
        Player.InputLocked = true;
        yield return Game.I.Fade(1f, 0.45f);
        if (outside) Player.Teleport(outside.position, outside.rotation);
        yield return new WaitForSeconds(0.2f);
        Player.InputLocked = false;
        Complete();
        yield return Game.I.Fade(0f, 0.6f);
    }

    void SetLamp(Color c)
    {
        if (!lamp) return;
        lamp.material.EnableKeyword("_EMISSION");
        lamp.material.SetColor("_EmissionColor", c * 4f);
        lamp.material.SetColor("_BaseColor", c);
    }
}
