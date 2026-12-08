using UnityEngine;

/// <summary>Trauma-based screen shake. CameraShake.Add(0.3f) from anywhere; the follow camera applies it.</summary>
public static class CameraShake
{
    static float trauma;
    static float seed = 13.7f;

    public static void Add(float amount) => trauma = Mathf.Clamp01(trauma + amount);

    public static Vector3 Offset(float dt)
    {
        if (trauma <= 0f) return Vector3.zero;
        trauma = Mathf.Max(0f, trauma - dt * 1.6f);
        float s = trauma * trauma * 0.25f;
        float t = Time.time * 25f;
        return new Vector3(Mathf.PerlinNoise(seed, t) - 0.5f, Mathf.PerlinNoise(seed + 7f, t) - 0.5f, 0f) * 2f * s;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => trauma = 0f;
}
