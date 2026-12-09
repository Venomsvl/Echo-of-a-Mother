using System.Collections;
using UnityEngine;

/// <summary>
/// When a room is cleared, the Shadow appears, walks into the exit portal and vanishes:
/// it is always one room ahead, which is why Clara keeps following it.
/// </summary>
public class ShadowGlimpse : MonoBehaviour
{
    public Transform portal;
    public float speed = 2.2f;
    public AudioClip vanishSound;

    public void Play()
    {
        gameObject.SetActive(true);
        StartCoroutine(Walk());
    }

    IEnumerator Walk()
    {
        var target = portal ? portal.position : transform.position + transform.forward * 5f;
        var startScale = transform.localScale;
        for (float t = 0; t < 8f; t += Time.deltaTime)
        {
            var to = target - transform.position; to.y = 0;
            if (to.magnitude < 0.6f) break;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 6f);
            transform.position += to.normalized * speed * Time.deltaTime;
            yield return null;
        }
        if (vanishSound) AudioSource.PlayClipAtPoint(vanishSound, transform.position, 0.8f);
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(startScale, new Vector3(0.01f, startScale.y * 1.3f, 0.01f), t / 0.6f);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
