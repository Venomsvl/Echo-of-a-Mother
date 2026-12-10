using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A zone that completes when the player is inside at the required size (e.g. Small in a vent,
/// Big on a pressure plate), optionally held for a time. Can move a "door" when done.
/// </summary>
public class SizeZone : Objective
{
    public enum Need { Any = -1, Small = 0, Normal = 1, Big = 2 }
    public Need requiredSize = Need.Any;
    public Vector3 size = new Vector3(2, 2, 2);
    public float holdSeconds = 0f;
    public Transform door;
    public Vector3 doorOffset = new Vector3(0, -4, 0);
    public float doorSeconds = 1.5f;
    public AudioClip sound;
    public Renderer indicator;
    [Tooltip("For low spaces: crawling at normal size counts as small enough.")]
    public bool crawlCounts;
    [Tooltip("Stepping off during a hold drains the count slowly instead of resetting it.")]
    public bool keepProgress;

    float held;

    void Update()
    {
        if (Done || !Player) return;
        var local = transform.InverseTransformPoint(Player.transform.position + Vector3.up * 0.2f);
        bool inside = Mathf.Abs(local.x) < size.x / 2 && local.y > -0.5f && local.y < size.y && Mathf.Abs(local.z) < size.z / 2;
        bool sizeOk = requiredSize == Need.Any || (PlayerSize && (int)PlayerSize.Size == (int)requiredSize)
                      || (requiredSize == Need.Small && crawlCounts && Player.Crawling); // low spaces: crawl in instead
        // keepProgress: stepping off only drains the count slowly (a bite doesn't wipe a long hold).
        held = inside && sizeOk ? held + Time.deltaTime : keepProgress ? Mathf.Max(0f, held - Time.deltaTime * 0.5f) : 0f;
        if (keepProgress && holdSeconds > 0f && held > 0f && !Done) GameHUD.Hint((inside && sizeOk ? "Holding... " : "Get back on! ") + Mathf.CeilToInt(Mathf.Max(0f, holdSeconds - held)) + "s left", 0.2f);
        if (indicator) indicator.material.SetColor("_EmissionColor", Color.Lerp(new Color(1f, 0.5f, 0.1f), new Color(0.2f, 1f, 0.5f), holdSeconds > 0 ? held / holdSeconds : (held > 0 ? 1 : 0)) * 2f);
        if (held > 0 && held >= holdSeconds)
        {
            OneShot(transform.position, sound);
            CameraShake.Add(0.2f);
            if (door) StartCoroutine(MoveDoor());
            Complete();
        }
    }

    IEnumerator MoveDoor()
    {
        Vector3 a = door.position, b = a + doorOffset;
        for (float t = 0; t < doorSeconds; t += Time.deltaTime)
        {
            door.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t / doorSeconds));
            yield return null;
        }
        door.position = b;
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 1f, 0.5f, 0.3f);
        Gizmos.DrawCube(Vector3.up * size.y / 2, size);
    }
}

