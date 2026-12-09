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
        bool chased = playerD < 6f || flee > 0f;
        if (to.magnitude > 0.2f && chased)
        {
            var next = thief.position + to.normalized * runSpeed * Time.deltaTime;
            if (Physics.Raycast(next + Vector3.up, Vector3.down, out var hit, 3f, ~LayerMask.GetMask("Player", "Tiny"), QueryTriggerInteraction.Ignore)) next.y = hit.point.y;
            thief.position = next;
            thief.rotation = Quaternion.Slerp(thief.rotation, Quaternion.LookRotation(to), Time.deltaTime * 10f);
            moving = 1f;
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
        // He bolts for the next hiding spot; Clara gets a moment's head start penalty.
        flee = 2.5f;
        yield return new WaitForSeconds(0.2f);
        active = true;
    }
}
