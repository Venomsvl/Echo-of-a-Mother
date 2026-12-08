using UnityEngine;

/// <summary>
/// Keeps a light attached to a resizable character proportional to it: range follows the
/// character's scale and intensity eases down when Small, so Clara's personal glow never
/// blows out at 0.3x or vanishes at 2.5x.
/// </summary>
[RequireComponent(typeof(Light))]
public class ScaleLightWithSize : MonoBehaviour
{
    Light lightSource;
    float baseRange, baseIntensity;

    void Awake()
    {
        lightSource = GetComponent<Light>();
        baseRange = lightSource.range;
        baseIntensity = lightSource.intensity;
    }

    void LateUpdate()
    {
        float s = transform.lossyScale.y;
        lightSource.range = baseRange * s;
        lightSource.intensity = baseIntensity * Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(0.3f, 1f, s));
    }
}
