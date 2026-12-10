using System.Collections;
using UnityEngine;

/// <summary>
/// A real door out of the lab. Locked (red lamp) until it becomes the current objective (Clara has the
/// keycard); then its panels slide open (green lamp) and she simply walks through. The objective is done
/// once she's out the other side.
/// </summary>
public class AirlockDoor : Objective
{
    public Transform[] slideUp = new Transform[0], slideDown = new Transform[0];
    public Collider[] alsoDisable = new Collider[0];
    public float slide = 2.8f;
    public Renderer lamp;
    public AudioClip openSound;
    bool open;

    public override Vector3 MarkerPosition => transform.position + Vector3.up * 1.4f;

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
        foreach (var c in alsoDisable) if (c) c.enabled = false;
        foreach (var t in slideUp) foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var t in slideDown) foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var t in slideUp) foreach (var a in t.GetComponentsInChildren<Animator>()) a.enabled = false;
        foreach (var t in slideDown) foreach (var a in t.GetComponentsInChildren<Animator>()) a.enabled = false;
        foreach (var a in GetComponentsInParent<Animator>()) a.enabled = false;
        var up0 = System.Array.ConvertAll(slideUp, t => t.position); var dn0 = System.Array.ConvertAll(slideDown, t => t.position);
        for (float t = 0; t < 1.3f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0, 1, t / 1.3f);
            for (int i = 0; i < slideUp.Length; i++) slideUp[i].position = up0[i] + Vector3.up * slide * k;
            for (int i = 0; i < slideDown.Length; i++) slideDown[i].position = dn0[i] + Vector3.down * slide * k;
            yield return null;
        }
        open = true;
    }

    void Update()
    {
        if (!open || Done || !Player) return;
        var lp = transform.InverseTransformPoint(Player.transform.position);
        if (lp.z > 1.2f && Mathf.Abs(lp.x) < 6f) Complete(); // out the other side
    }

    void SetLamp(Color c)
    {
        if (!lamp) return;
        lamp.material.EnableKeyword("_EMISSION");
        lamp.material.SetColor("_EmissionColor", c * 4f);
        lamp.material.SetColor("_BaseColor", c);
    }
}
