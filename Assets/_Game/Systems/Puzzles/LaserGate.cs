using UnityEngine;

/// <summary>
/// A security gate of laser beams across a corridor. Beams sweep up and down on their own timings;
/// touching one costs a heart and knocks Clara back. Low beams are jumped, high ones crawled or
/// shrunk under; the sweeping ones need timing (or the Chrono-Amber, once she has it).
/// </summary>
public class LaserGate : MonoBehaviour
{
    [System.Serializable]
    public class Beam
    {
        public LineRenderer line;
        public float low = 0.3f, high = 1.6f;   // sweep range (local height)
        public float speed = 0f;                // 0 = fixed at low
        public float phase;
        public float z;                          // row depth (local)
    }
    public Beam[] beams = new Beam[0];
    public float halfWidth = 4f;
    public AudioClip zap;
    float cool;

    void Update()
    {
        bool frozen = Freezable.IsFrozen(this);
        cool -= Time.deltaTime;
        var player = PlayerHealth.I;
        foreach (var b in beams)
        {
            if (!b.line) continue;
            if (!frozen && b.speed > 0) b.phase += Time.deltaTime * b.speed;
            float h = b.speed > 0 ? Mathf.Lerp(b.low, b.high, 0.5f - 0.5f * Mathf.Cos(b.phase)) : b.low;
            var a = transform.TransformPoint(new Vector3(-halfWidth, h, b.z));
            var c = transform.TransformPoint(new Vector3(halfWidth, h, b.z));
            b.line.SetPosition(0, a); b.line.SetPosition(1, c);
            if (!player || cool > 0) continue;
            // Does the beam cross Clara's body?
            var p = player.transform.position;
            var lp = transform.InverseTransformPoint(p);
            float sc = player.transform.lossyScale.y;
            var pc = player.GetComponent<PlayerController>();
            float bodyH = (pc && pc.Crawling ? 0.8f : 1.75f) * sc;
            float footY = lp.y;
            if (Mathf.Abs(lp.z - b.z) < 0.25f * Mathf.Max(0.5f, sc) && Mathf.Abs(lp.x) < halfWidth && h > footY + 0.05f && h < footY + bodyH)
            {
                cool = 0.8f;
                var back = transform.forward * (lp.z >= b.z ? 1f : -1f);
                if (zap) AudioSource.PlayClipAtPoint(zap, p, 0.8f);
                player.Damage(1, back * 6f + Vector3.up * 3f);
            }
        }
    }
}
