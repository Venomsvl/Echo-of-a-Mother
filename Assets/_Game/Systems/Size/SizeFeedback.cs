using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Screen feedback for the size device (GDD "Size-change feedback"):
/// - Small: depth of field so the world feels huge.
/// - Big: the screen edges darken, as if the Shadow is creeping in (a story clue).
/// - Any shrink or grow: black edges creep in for a moment, then ease back.
/// - Blocked grow: quick red flash and small shake.
/// Creates its own high-priority global Volume at runtime, so no scene setup is needed.
/// </summary>
[RequireComponent(typeof(SizeDevice))]
public class SizeFeedback : MonoBehaviour
{
    public float blendSpeed = 4f;
    [Range(0f, 1f)] public float bigShadowVignette = 0.42f;

    SizeDevice device;
    Volume smallVolume, bigVolume, flashVolume, edgeVolume;
    [Range(0f, 1f)] public float changeEdges = 0.68f; // black edges that creep in for a moment on every shrink / grow
    float edgeT; PlayerSize lastSize;
    ColorAdjustments flash;
    float flashT;

    void Awake()
    {
        device = GetComponent<SizeDevice>();

        smallVolume = MakeVolume("Size_Small_DOF", 50);
        var dof = smallVolume.profile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(2.5f);
        dof.gaussianEnd.Override(14f);
        dof.gaussianMaxRadius.Override(1.2f);
        dof.highQualitySampling.Override(true);

        bigVolume = MakeVolume("Size_Big_Shadow", 51);
        var v = bigVolume.profile.Add<Vignette>(true);
        v.intensity.Override(bigShadowVignette);
        v.smoothness.Override(0.55f);
        v.color.Override(new Color(0.03f, 0.0f, 0.06f));
        var ca = bigVolume.profile.Add<ColorAdjustments>(true);
        ca.saturation.Override(-12f);

        flashVolume = MakeVolume("Size_Blocked_Flash", 52);
        flash = flashVolume.profile.Add<ColorAdjustments>(true);
        flash.colorFilter.Override(new Color(1f, 0.45f, 0.45f));

        edgeVolume = MakeVolume("Size_Change_Edges", 53);
        var ev = edgeVolume.profile.Add<Vignette>(true);
        ev.intensity.Override(changeEdges);
        ev.smoothness.Override(0.6f);
        ev.rounded.Override(false);
        ev.color.Override(Color.black);
        lastSize = device.Size;

        device.GrowBlocked += OnBlocked;
    }

    void OnDestroy()
    {
        if (device) device.GrowBlocked -= OnBlocked;
        foreach (var vol in new[] { smallVolume, bigVolume, flashVolume, edgeVolume })
            if (vol) { Destroy(vol.profile); Destroy(vol.gameObject); }
    }

    void OnBlocked()
    {
        flashT = 1f;
        CameraShake.Add(0.25f);
    }

    void Update()
    {
        float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        smallVolume.weight = Mathf.Lerp(smallVolume.weight, device.Size == PlayerSize.Small ? 1f : 0f, k);
        bigVolume.weight = Mathf.Lerp(bigVolume.weight, device.Size == PlayerSize.Big ? 1f : 0f, k);
        // Shrink or grow: the edges darken quickly, then slowly ease back.
        if (device.Size != lastSize) { lastSize = device.Size; edgeT = 2.4f; }
        edgeT = Mathf.Max(0f, edgeT - Time.deltaTime);
        edgeVolume.weight = edgeT > 1.9f ? Mathf.InverseLerp(2.4f, 1.9f, edgeT) : Mathf.SmoothStep(0f, 1f, edgeT / 1.9f); // creep in over 0.5 s, ease out over 1.9 s
        flashT = Mathf.Max(0f, flashT - Time.deltaTime * 4f);
        flashVolume.weight = flashT;
    }

    static Volume MakeVolume(string name, float priority)
    {
        var go = new GameObject(name);
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = priority;
        vol.weight = 0f;
        vol.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        return vol;
    }
}
