using System.Collections;
using UnityEngine;

/// <summary>
/// The opening's turning point, acted out on screen: a tear opens, the Shadow steps out, Clara and
/// Adam turn to it, it walks over, lifts Adam and carries him back through the tear.
/// Started by the first beat of the "TheShadow" story sequence.
/// </summary>
public class AbductionScene : MonoBehaviour
{
    public Transform shadow, adam, tear;
    public AudioClip tearSound;
    public float carryHeight = 1.25f;   // where Adam is held, metres above the Shadow's feet

    public void Play() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        float clock = 0f; // paced to the cutscene's lines: appear (~3 s), reach him (~6 s), gone (~10 s)
        var player = FindAnyObjectByType<PlayerController>();
        var companion = adam ? adam.GetComponent<AdamCompanion>() : null;
        if (tear) { tear.gameObject.SetActive(true); tear.localScale = Vector3.zero; }
        if (tearSound && tear) AudioSource.PlayClipAtPoint(tearSound, tear.position);
        var home = tear ? tear.position : shadow.position;
        shadow.gameObject.SetActive(true);
        shadow.position = home;
        if (companion) { companion.follow = false; companion.lookTarget = shadow; }

        // The tear blooms open; everyone turns to look.
        for (float t = 0; t < 3.0f; t += Time.deltaTime)
        {
            if (tear) tear.localScale = Vector3.one * Mathf.SmoothStep(0, 1, t / 1.0f);
            Face(player ? player.transform : null, shadow.position, 240f);
            yield return null;
        }
        clock = 3f;

        // It walks to Adam. Adam backs away a step.
        float spd = 1.2f; // slow and deliberate
        while (adam && Flat(adam.position - shadow.position).magnitude > 0.75f * Mathf.Max(1f, shadow.lossyScale.y))
        {
            var to = Flat(adam.position - shadow.position);
            shadow.position += to.normalized * spd * Time.deltaTime;
            shadow.rotation = Quaternion.RotateTowards(shadow.rotation, Quaternion.LookRotation(to), 300f * Time.deltaTime);
            adam.position -= to.normalized * 0.35f * Time.deltaTime;
            Face(player ? player.transform : null, shadow.position, 240f);
            clock += Time.deltaTime;
            yield return null;
        }
        while (clock < 5.8f) { clock += Time.deltaTime; Face(player ? player.transform : null, shadow.position, 240f); yield return null; }

        // Lifts him up.
        if (adam)
        {
            if (companion) companion.lookTarget = player ? player.transform : null; // he reaches back to Mom
            var from = adam.position;
            var fromRot = adam.rotation;
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / 1.1f);
                var hold = shadow.position + shadow.forward * 0.45f * shadow.lossyScale.y + Vector3.up * carryHeight * shadow.lossyScale.y / 1.6f;
                adam.position = Vector3.Lerp(from, hold, k);
                adam.rotation = Quaternion.Slerp(fromRot, Quaternion.LookRotation(-shadow.forward), k);
                yield return null;
            }
            adam.SetParent(shadow, true);
            // He struggles in its grip for a moment, reaching for Mom.
            for (float t = 0; t < 1.0f; t += Time.deltaTime) { adam.localPosition += Vector3.right * Mathf.Sin(Time.time * 18f) * 0.003f; yield return null; }
        }
        clock = Mathf.Max(clock, 5.8f) + 2.1f;

        // Carries him back through the tear.
        while (Flat(home - shadow.position).magnitude > 0.2f)
        {
            var to = Flat(home - shadow.position);
            shadow.position += to.normalized * Mathf.Min(spd * Time.deltaTime, to.magnitude);
            shadow.rotation = Quaternion.RotateTowards(shadow.rotation, Quaternion.LookRotation(to), 300f * Time.deltaTime);
            if (adam) adam.localPosition += Vector3.right * Mathf.Sin(Time.time * 18f) * 0.002f; // he struggles
            Face(player ? player.transform : null, shadow.position, 240f);
            clock += Time.deltaTime;
            yield return null;
        }
        while (clock < 9.6f) { clock += Time.deltaTime; yield return null; } // at the tear's edge, as the line ends

        // ...and they're gone.
        var s0 = shadow.localScale;
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            shadow.localScale = s0 * (1f - t / 0.6f);
            yield return null;
        }
        shadow.gameObject.SetActive(false);
        if (adam) adam.gameObject.SetActive(false);
        for (float t = 0; t < 0.8f; t += Time.deltaTime)
        {
            if (tear) tear.localScale = Vector3.one * (1f - t / 0.8f);
            yield return null;
        }
        if (tear) tear.gameObject.SetActive(false);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

    static void Face(Transform who, Vector3 at, float degPerSec)
    {
        if (!who) return;
        var d = Flat(at - who.position);
        if (d.sqrMagnitude > 0.01f) who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(d), degPerSec * Time.deltaTime);
    }
}
