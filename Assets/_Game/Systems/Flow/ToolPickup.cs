using UnityEngine;

/// <summary>
/// The thing Clara earns at the end of a room, as an object in the world: it appears (at the boss's
/// wreck), glows and bobs, the objective marker points at it, and walking into it picks it up.
/// Tools (the Stasis Beam) are added to her belt; keepsakes (Adam's toy robot) just tell the story.
/// </summary>
public class ToolPickup : MonoBehaviour
{
    public Tool tool;
    [TextArea] public string pickupText;       // for keepsakes (tools announce themselves)
    [TextArea] public string findHint = "Something is glowing in the wreck. Go and pick it up.";
    public Transform dropFrom;                 // appears on the ground under this (the boss)
    public bool dropNearPlayer;                // or right in front of Clara
    public AudioClip sound;
    public bool PickedUp { get; private set; }
    public bool Showing => gameObject.activeInHierarchy && !PickedUp;
    Vector3 home;

    public void Appear()
    {
        var at = transform.position;
        var player = FindAnyObjectByType<PlayerController>();
        if (dropNearPlayer && player)
        {
            var fwd = player.transform.forward; fwd.y = 0;
            at = player.transform.position + (fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward) * 1.8f;
        }
        else if (dropFrom)
        {
            at = dropFrom.position;
            // Slightly toward Clara, so it isn't buried inside the wreck.
            if (player) { var d = player.transform.position - at; d.y = 0; if (d.magnitude > 2f) at += d.normalized * 1.6f; }
        }
        // Land on the floor, not on top of the wreck it came from.
        var hits = Physics.RaycastAll(at + Vector3.up * 2f, Vector3.down, 14f, ~LayerMask.GetMask("Player", "Tiny", "Ignore Raycast"), QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
        // Somewhere she can reach: skip the wreck itself and anything above her head (a vent roof, a shelf).
        float reachY = player ? player.transform.position.y + 0.7f : float.MaxValue;
        foreach (var h in hits) { if (dropFrom && h.transform.IsChildOf(dropFrom)) continue; if (h.point.y > reachY) continue; at = h.point; break; }
        home = at + Vector3.up * 0.9f;
        transform.position = home;
        gameObject.SetActive(true);
        DustPuff.Spawn(at, 1.5f, new Color(1f, 0.9f, 0.6f));
    }

    void Update()
    {
        if (PickedUp) return;
        transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2.2f) * 0.12f;
        transform.Rotate(0, 70f * Time.deltaTime, 0, Space.World);
        var player = FindAnyObjectByType<PlayerController>();
        if (!player || player.InputLocked) return;
        var d = player.transform.position - home; d.y = 0;
        if (d.magnitude < 1.6f * Mathf.Max(1f, player.transform.lossyScale.y) && Mathf.Abs(player.transform.position.y - home.y) < 3f) Pick();
    }

    void Pick()
    {
        PickedUp = true;
        if (sound) AudioSource.PlayClipAtPoint(sound, transform.position, 0.9f);
        DustPuff.Spawn(transform.position, 0.8f, new Color(1f, 0.9f, 0.6f));
        CameraShake.Add(0.15f);
        if (tool != Tool.None) ToolBelt.Grant(tool);
        else if (!string.IsNullOrEmpty(pickupText)) GameHUD.Hint(RoomDirector.Format(pickupText), 6f);
        gameObject.SetActive(false);
    }
}
