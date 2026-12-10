using System.Collections;
using UnityEngine;

/// <summary>
/// The size device on Clara's workbench. When she reaches it (the grab objective completes),
/// she turns to it, it flies into her left hand and snaps onto her wrist, and the device switches on.
/// </summary>
public class DevicePickup : MonoBehaviour
{
    public Objective grab;
    public AudioClip pickupSound;
    Vector3 home;

    void Start()
    {
        home = transform.position;
        if (grab) grab.Completed += _ => StartCoroutine(Pick());
    }

    void Update()
    {
        // Idle: hovers and turns slowly over the bench so it catches the eye.
        if (!picking) { transform.position = home + Vector3.up * (0.05f + Mathf.Sin(Time.time * 2f) * 0.03f); transform.Rotate(0, 50f * Time.deltaTime, 0, Space.World); }
    }

    bool picking;

    IEnumerator Pick()
    {
        picking = true;
        var player = FindAnyObjectByType<PlayerController>();
        if (!player) { SizeDevice.Equipped = true; gameObject.SetActive(false); yield break; }
        player.InputLocked = true;
        var anim = player.GetComponentInChildren<Animator>();
        Transform Hand() => anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftHand) : player.transform;
        // She turns to the bench.
        for (float t = 0; t < 0.4f; t += Time.deltaTime)
        {
            var d = transform.position - player.transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, Quaternion.LookRotation(d), 540f * Time.deltaTime);
            yield return null;
        }
        if (pickupSound) AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.9f);
        // It flies into her hand, shrinking down to wrist size.
        var from = transform.position; var s0 = transform.localScale;
        for (float t = 0; t < 0.55f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0, 1, t / 0.55f);
            transform.position = Vector3.Lerp(from, Hand().position, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.25f;
            transform.localScale = s0 * Mathf.Lerp(1f, 0.35f, k);
            yield return null;
        }
        SizeDevice.Equipped = true;
        DustPuff.Spawn(Hand().position, 0.4f, new Color(0.3f, 0.9f, 1f));
        CameraShake.Add(0.15f);
        player.InputLocked = false;
        GameHUD.Hint(RoomDirector.Format("The size device is on your wrist. {Shrink} shrink, {Grow} grow."), 5f);
        gameObject.SetActive(false);
    }
}
