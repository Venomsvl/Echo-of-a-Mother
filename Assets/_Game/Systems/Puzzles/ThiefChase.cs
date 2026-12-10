using System.Collections;
using UnityEngine;

/// <summary>
/// Room 3 boss: the red-scarf Tiny steals the toy robot and runs. Catch him three times.
/// He hops between hiding spots; while Clara is Big he hides (Tinies flee from Big), so she has to
/// stay Normal or Small to tag him, and Small to follow him through the narrow gaps.
/// </summary>
public class ThiefChase : Objective
{
    public Transform thief;
    public override Vector3 MarkerPosition => thief ? thief.position : transform.position;
    public Transform[] hidingSpots = new Transform[0];
    public int tagsNeeded = 3;
    public float runSpeed = 2.4f;
    public float catchDistance = 0.7f;
    public AudioClip tagSound, laughSound;
    public bool active;

    int tags, spot;
    float flee;
    ProceduralAnimator anim;
    AudioSource voice;

    void Start()
    {
        anim = thief ? thief.GetComponentInChildren<ProceduralAnimator>() : null;
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 0.6f;
    }

    public override void BeginObjective() { base.BeginObjective(); Activate(); }

    public void Activate()
    {
        active = true;
        Game.I.ShowBoss("The Thief", 1f);
    }

    void Update()
    {
        if (!active || Done || !thief || hidingSpots.Length == 0 || !Player) return;
        var goal = hidingSpots[spot].position;
        var to = goal - thief.position; to.y = 0;
        float moving = 0;
        var playerD = Vector3.Distance(Player.transform.position, thief.position);
        flee -= Time.deltaTime;
        bool chased = (playerD < 6f || flee > 0f) && !Freezable.IsFrozen(thief);
        if (to.magnitude > 0.2f && chased)
        {
            var dir = StepDir(to.normalized);
            if (dir != Vector3.zero)
            {
                thief.position = groundedNext;
                thief.rotation = Quaternion.Slerp(thief.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
                moving = 1f;
            }
            else if (blockedFor > 1.5f) { spot = (spot + 1) % hidingSpots.Length; blockedFor = 0f; } // stuck: pick another spot
        }
        else
        {
            var look = Player.transform.position - thief.position; look.y = 0;
            if (look.sqrMagnitude > 0.01f) thief.rotation = Quaternion.Slerp(thief.rotation, Quaternion.LookRotation(look), Time.deltaTime * 4f);
        }
        if (anim) anim.externalSpeed01 = moving;

        bool big = PlayerSize && PlayerSize.Size == global::PlayerSize.Big;
        if (big && playerD < 3f) { GameHUD.Hint(RoomDirector.Format("He's too scared of you while you're Big! Shrink with {Shrink}."), 2.5f); }
        if (!big && flee <= 0f && playerD < catchDistance + 0.3f * Player.transform.localScale.y) StartCoroutine(Tagged());
    }

    Vector3 groundedNext;
    float blockedFor;
    static readonly float[] Angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };

    /// <summary>
    /// He runs on the ground like Clara does: a step is only taken if nothing blocks it at knee height
    /// and the floor there is within a small step of where he stands (no hopping onto walls or
    /// furniture). If the straight line is blocked he steers around it.
    /// </summary>
    Vector3 StepDir(Vector3 want)
    {
        int mask = ~LayerMask.GetMask("Player", "Tiny", "Ignore Raycast");
        float step = runSpeed * Time.deltaTime, maxRise = 0.18f;
        var pos = thief.position;
        foreach (var a in Angles)
        {
            var d = Quaternion.Euler(0, a, 0) * want;
            if (Physics.Raycast(pos + Vector3.up * 0.1f, d, 0.25f + step, mask, QueryTriggerInteraction.Ignore)) continue;
            var next = pos + d * step;
            if (!Physics.Raycast(next + Vector3.up * maxRise, Vector3.down, out var hit, maxRise + 0.6f, mask, QueryTriggerInteraction.Ignore)) continue;
            if (Mathf.Abs(hit.point.y - pos.y) > maxRise) continue;
            next.y = hit.point.y;
            groundedNext = next;
            blockedFor = 0f;
            return d;
        }
        blockedFor += Time.deltaTime;
        return Vector3.zero;
    }

    IEnumerator Tagged()
    {
        active = false;
        tags++;
        OneShot(thief.position, tagSound);
        DustPuff.Spawn(thief.position, 0.8f, new Color(1f, 0.3f, 0.3f));
        CameraShake.Add(0.2f);
        Game.I.ShowBoss("The Thief", 1f - (float)tags / tagsNeeded);
        if (tags >= tagsNeeded)
        {
            Game.I.ShowBoss(null);
            Complete();
            yield break;
        }
        GameHUD.Hint(tags == 1 ? "Got him! ...but he slipped away again." : "Almost! One more time!", 3f);
        if (laughSound) voice.PlayOneShot(laughSound);
        yield return new WaitForSeconds(0.3f);
        spot = (spot + 1) % hidingSpots.Length;
        runSpeed *= 1.12f; // he gets quicker every time he's caught
        // He bolts for the next hiding spot; Clara gets a moment's head start penalty.
        flee = 2.5f;
        yield return new WaitForSeconds(0.2f);
        active = true;
    }
}
