using System.Collections;
using UnityEngine;

/// <summary>
/// Room 4: Clara carries the toy robot Adam dropped in the courtyard. During the Shadow fight she can
/// hold it up ({UseTool}): its little eyes light up and the Shadow reels back, unable to attack for a few
/// seconds. That's the window to reach a tower. It needs time to recharge between uses.
/// </summary>
public class ShadowToy : MonoBehaviour
{
    public Boss boss;
    public float range = 18f, stunSeconds = 4f, cooldown = 8f;
    public AudioClip sound;
    public GameObject toyModel; // shown in Clara's hand while it glows (optional)

    float ready;
    bool fighting, told;
    PlayerController player;

    void Start()
    {
        if (boss) { boss.onBegin.AddListener(() => fighting = true); }
        if (toyModel) toyModel.SetActive(false);
    }

    void Update()
    {
        if (!fighting || !boss || boss.Done) return;
        if (!player) player = FindAnyObjectByType<PlayerController>();
        if (!player || player.InputLocked) return;
        ready -= Time.deltaTime;
        if (!told) { told = true; GameHUD.Hint(RoomDirector.Format("You still have Adam's robot. Hold it up with {UseTool} to make the Shadow back off."), 6f); }
        if (!GameInput.UseTool.WasPressedThisFrame()) return;
        if (ready > 0) { GameHUD.Hint("The robot's eyes are still recharging... (" + Mathf.CeilToInt(ready) + ")", 1.2f); return; }
        ready = cooldown;
        StartCoroutine(Glow());
        float d = Vector3.Distance(player.transform.position, boss.body.position);
        if (d <= range * Mathf.Max(1f, player.transform.lossyScale.y)) { boss.Repel(player.transform.position, stunSeconds); GameHUD.Hint("\"Mom!\" squeaks the little robot. The Shadow recoils. Go for a tower!", 3f); }
        else GameHUD.Hint("Too far away. Get closer to the Shadow.", 2f);
    }

    IEnumerator Glow()
    {
        var at = player.transform;
        if (sound) AudioSource.PlayClipAtPoint(sound, at.position, 0.9f);
        CameraShake.Add(0.2f);
        var go = new GameObject("RobotGlow");
        var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.85f, 0.45f); l.range = 12f;
        if (toyModel) toyModel.SetActive(true);
        for (float t = 0; t < 1.2f; t += Time.deltaTime)
        {
            go.transform.position = at.position + at.forward * 0.6f + Vector3.up * 1.3f * Mathf.Max(1f, at.lossyScale.y);
            if (toyModel) { toyModel.transform.position = go.transform.position; toyModel.transform.rotation = Quaternion.LookRotation(at.forward); }
            l.intensity = Mathf.Sin(t / 1.2f * Mathf.PI) * 8f;
            yield return null;
        }
        if (toyModel) toyModel.SetActive(false);
        Destroy(go);
    }
}
