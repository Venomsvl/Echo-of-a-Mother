using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Glowing exit that loads the next part of the story when the player walks into it.</summary>
public class ExitPortal : MonoBehaviour
{
    public float radius = 1.5f;
    public AudioClip whoosh;
    public string nextScene;  // empty = next in Game.Flow
    bool used;
    Transform ring;

    void Start() { ring = transform.Find("Ring"); }

    void Update()
    {
        if (ring) ring.Rotate(0, 0, 60 * Time.deltaTime, Space.Self);
        if (used) return;
        var p = FindAnyObjectByType<PlayerController>();
        if (!p) return;
        var a = p.transform.position; var b = transform.position; a.y = b.y = 0;
        if (Vector3.Distance(a, b) < radius * Mathf.Max(1f, p.transform.localScale.y * 0.7f) && Mathf.Abs(p.transform.position.y - transform.position.y) < 3f)
        {
            used = true;
            if (whoosh) AudioSource.PlayClipAtPoint(whoosh, transform.position);
            p.InputLocked = true;
            if (string.IsNullOrEmpty(nextScene)) Game.I.Next(); else Game.I.Load(nextScene);
        }
    }
}
