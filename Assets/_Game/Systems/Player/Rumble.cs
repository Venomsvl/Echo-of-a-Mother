using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gamepad rumble. Call Rumble.Pulse(...) from anywhere; presets cover the GDD moments.
/// Motors are always stopped when the pulse ends, the game pauses, or play stops.
/// </summary>
public class Rumble : MonoBehaviour
{
    static Rumble instance;
    Coroutine running;

    public static bool Enabled = true;

    public static void Grow() => Pulse(0.25f, 0.55f, 0.25f);
    public static void BigLanding() => Pulse(0.8f, 0.35f, 0.22f);
    public static void BossHit() => Pulse(1f, 1f, 0.45f);

    public static void Pulse(float low, float high, float seconds)
    {
        if (!Enabled || Gamepad.current == null) return;
        if (instance == null)
        {
            var go = new GameObject("[Rumble]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Rumble>();
        }
        if (instance.running != null) instance.StopCoroutine(instance.running);
        instance.running = instance.StartCoroutine(instance.Run(low, high, seconds));
    }

    IEnumerator Run(float low, float high, float seconds)
    {
        var pad = Gamepad.current;
        pad.SetMotorSpeeds(low, high);
        yield return new WaitForSecondsRealtime(seconds);
        pad.SetMotorSpeeds(0f, 0f);
        running = null;
    }

    public static void StopAll() => Gamepad.current?.ResetHaptics();

    void OnApplicationPause(bool paused) { if (paused) StopAll(); }
    void OnDisable() => StopAll();
}
