using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Something the Chrono-Amber can freeze in time: while frozen its animators stop, it's wrapped in
/// amber, and scripts that move it (bosses, the thief, laser gates) check <see cref="IsFrozen"/>.
/// </summary>
public class Freezable : MonoBehaviour
{
    public static readonly List<Freezable> All = new List<Freezable>();
    public bool Frozen { get; private set; }
    public Transform aim;   // where to aim (defaults to the middle of its renderers)

    void OnEnable() => All.Add(this);
    void OnDisable() { All.Remove(this); if (Frozen) Unfreeze(); }

    public Vector3 AimPoint
    {
        get
        {
            if (aim) return aim.position;
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return transform.position;
            var b = rs[0].bounds; foreach (var r in rs) if (!(r is ParticleSystemRenderer) && !(r is LineRenderer)) b.Encapsulate(r.bounds);
            return b.center;
        }
    }

    public static bool IsFrozen(Component c)
    {
        if (!c) return false;
        var f = c.GetComponentInParent<Freezable>();
        return f && f.Frozen;
    }

    GameObject shell;
    readonly List<Animator> stopped = new List<Animator>();
    static Material amber;

    public void Freeze(float seconds) { if (!Frozen) StartCoroutine(Run(seconds)); }

    IEnumerator Run(float seconds)
    {
        Frozen = true;
        foreach (var a in GetComponentsInChildren<Animator>()) if (a.speed > 0) { a.speed = 0; stopped.Add(a); }
        if (!amber) { amber = new Material(Shader.Find("Sprites/Default")); amber.color = new Color(1f, 0.62f, 0.12f, 0.38f); }
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) if (!(r is ParticleSystemRenderer) && !(r is LineRenderer)) b.Encapsulate(r.bounds);
            shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(shell.GetComponent<Collider>());
            shell.name = "AmberShell";
            shell.transform.SetParent(transform, true);
            shell.transform.position = b.center;
            shell.transform.localScale = Vector3.one; // reset, then size in world space
            var ls = transform.lossyScale;
            shell.transform.localScale = new Vector3(b.size.x * 1.15f / Mathf.Max(ls.x, 0.001f), b.size.y * 1.1f / Mathf.Max(ls.y, 0.001f), b.size.z * 1.15f / Mathf.Max(ls.z, 0.001f));
            shell.GetComponent<Renderer>().sharedMaterial = amber;
            var l = shell.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.65f, 0.2f); l.range = Mathf.Max(3f, b.size.magnitude); l.intensity = 2f;
        }
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            // Flickers in the last second as a warning.
            if (shell) shell.SetActive(t < seconds - 1f || Mathf.Repeat(t * 8f, 1f) > 0.4f);
            yield return null;
        }
        Unfreeze();
    }

    void Unfreeze()
    {
        Frozen = false;
        foreach (var a in stopped) if (a) a.speed = 1f;
        stopped.Clear();
        if (shell) Destroy(shell);
    }
}
