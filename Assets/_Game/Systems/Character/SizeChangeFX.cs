using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Each time Clara changes size she flickers as a ghost (Ghost Effect Shader) for a moment,
/// with a burst of sparkles. Later in the game the burst gets darker: the Shadow creeping in.
/// </summary>
public class SizeChangeFX : MonoBehaviour
{
    public Material ghostMaterial;
    public GameObject burstEffect;
    public float seconds = 1.1f;

    SizeDevice device;
    readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();
    Coroutine running;

    void Start()
    {
        device = GetComponent<SizeDevice>();
        if (device) device.SizeChanged += OnSize;
    }

    void OnDestroy() { if (device) device.SizeChanged -= OnSize; }

    void OnSize(PlayerSize from, PlayerSize to)
    {
        if (burstEffect)
        {
            var fx = Instantiate(burstEffect, transform.position + Vector3.up * 0.8f * transform.localScale.y, Quaternion.identity);
            fx.transform.localScale *= Mathf.Max(0.4f, transform.localScale.y);
            Destroy(fx, 3f);
        }
        if (!ghostMaterial) return;
        if (running != null) { StopCoroutine(running); Restore(); }
        running = StartCoroutine(Flicker());
    }

    IEnumerator Flicker()
    {
        originals.Clear();
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            originals[r] = r.sharedMaterials;
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
            r.sharedMaterials = mats;
        }
        float t = 0;
        bool ghost = true;
        while (t < seconds)
        {
            float gap = Mathf.Lerp(0.05f, 0.16f, t / seconds);
            yield return new WaitForSeconds(gap);
            t += gap;
            ghost = !ghost || t < seconds * 0.4f;
            foreach (var kv in originals)
            {
                if (!kv.Key) continue;
                if (ghost) { var m = new Material[kv.Value.Length]; for (int i = 0; i < m.Length; i++) m[i] = ghostMaterial; kv.Key.sharedMaterials = m; }
                else kv.Key.sharedMaterials = kv.Value;
            }
        }
        Restore();
        running = null;
    }

    void Restore()
    {
        foreach (var kv in originals) if (kv.Key) kv.Key.sharedMaterials = kv.Value;
        originals.Clear();
    }
}
