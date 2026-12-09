using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Glowing gem that gives back one energy cell.</summary>
public class EnergyCore : MonoBehaviour
{
    public AudioClip pickupSound;
    public float spin = 90f;
    Vector3 home;
    void Start() { home = transform.position; }
    void Update()
    {
        transform.Rotate(0, spin * Time.deltaTime, 0, Space.World);
        transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2.5f + home.x) * 0.1f;
        var p = FindAnyObjectByType<SizeDevice>();
        if (p && Vector3.Distance(p.transform.position + Vector3.up * 0.5f * p.CurrentScale, transform.position) < 0.5f + 0.4f * p.CurrentScale)
        {
            if (p.Cells >= p.maxCells) return;
            p.AddCell();
            if (pickupSound) AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.8f);
            DustPuff.Spawn(transform.position, 0.6f, new Color(0.4f, 0.9f, 1f));
            Destroy(gameObject);
        }
    }
}

