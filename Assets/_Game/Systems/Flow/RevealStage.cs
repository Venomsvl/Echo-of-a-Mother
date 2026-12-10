using UnityEngine;

/// <summary>
/// Room 4's reveal: when the talk begins, Clara (back to normal size) and the Shadow stand face to face,
/// the Shadow scaled to exactly her height, and Adam beside them, all set down on the real floor.
/// Hooked to the reveal's story beats: Stage() on the first, TurnToClara() when "it turns", ShowAdam() when he speaks.
/// </summary>
public class RevealStage : MonoBehaviour
{
    public Transform claraSpot, figureSpot, adamSpot;
    public GameObject figure, adam;

    PlayerController player;

    public void Stage()
    {
        player = FindAnyObjectByType<PlayerController>();
        var sd = player ? player.GetComponent<SizeDevice>() : null;
        if (sd) sd.ForceSize(PlayerSize.Normal);
        if (player)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.transform.position = Ground(claraSpot.position, player.transform);
            player.transform.rotation = Face(claraSpot.position, figureSpot.position);
            if (cc) cc.enabled = true;
        }
        if (figure)
        {
            figure.SetActive(true);
            figure.transform.position = Ground(figureSpot.position, figure.transform);
            // Its back to her at first: "A figure sits with its back turned".
            figure.transform.rotation = Face(claraSpot.position, figureSpot.position);
            MatchHeight();
        }
        if (adam) adam.SetActive(false);
    }

    public void TurnToClara()
    {
        if (!figure || !player) return;
        figure.transform.rotation = Face(figure.transform.position, player.transform.position);
    }

    public void ShowAdam()
    {
        if (!adam) return;
        adam.SetActive(true);
        adam.transform.position = Ground(adamSpot.position, adam.transform);
        var mid = (claraSpot.position + figureSpot.position) / 2f;
        adam.transform.rotation = Face(adam.transform.position, player ? player.transform.position : mid);
    }

    // Same size as Clara: scale the figure until its model is exactly her height.
    void MatchHeight()
    {
        float clara = player ? Height(player.gameObject) : 0f, fig = Height(figure);
        if (clara > 0.2f && fig > 0.05f) figure.transform.localScale *= clara / fig;
        figure.transform.position = Ground(figureSpot.position, figure.transform);
    }

    static float Height(GameObject g)
    {
        var rs = g.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (rs.Length == 0) return 0f;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.size.y;
    }

    static Quaternion Face(Vector3 from, Vector3 to)
    {
        var d = to - from; d.y = 0f;
        return d.sqrMagnitude > 0.001f ? Quaternion.LookRotation(d) : Quaternion.identity;
    }

    /// <summary>The floor under a point (the fort's mattresses are higher than its base), ignoring the character itself.</summary>
    static Vector3 Ground(Vector3 p, Transform self)
    {
        float best = float.MinValue;
        // Low start: never land on the hanging planets or the tent.
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 1.2f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
            if (!h.transform.IsChildOf(self) && !h.collider.GetComponentInParent<PlayerController>() && h.point.y > best) best = h.point.y;
        if (best > float.MinValue) p.y = best + 0.02f;
        return p;
    }
}
