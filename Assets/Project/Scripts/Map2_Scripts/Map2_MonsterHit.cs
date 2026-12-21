using UnityEngine;
using Unity.Cinemachine;

public class Map2_MonsterHit : MonoBehaviour
{
    [SerializeField] private int damage = 5;
    [SerializeField] private float attackInterval = 2f;   // seconds between two bites
    [SerializeField] private AudioClip hitSound;
    private CinemachineImpulseSource shake;   // null = no shake
    private float nextBite;                   // the time when it may bite again

    void Start()
    {
        // the Impulse Source on this same monster, if it has one
        shake = GetComponent<CinemachineImpulseSource>();
    }

    // Stay, not Enter: it keeps biting while we stand next to it
    void OnTriggerStay(Collider other)
    {
        // Who? only the player
        if (!other.CompareTag("Player")) return;
        if (Time.time < nextBite) return;
        nextBite = Time.time + attackInterval;

        // Act: take health (the collider may sit on a child, so look upwards too)
        other.GetComponentInParent<Map2_PlayerHealth>().Hurt(damage);
        // ...and give the camera a short bump
        if (shake != null) shake.GenerateImpulse();
        // ...and the hand flinches
        Map2_PlayerAnimator anim = other.GetComponentInParent<Map2_PlayerAnimator>();
        if (anim != null) anim.Hit();
        // ...and we hear it, from the player's own speaker
        AudioSource voice = other.GetComponentInParent<AudioSource>();
        if (voice != null && hitSound != null) voice.PlayOneShot(hitSound);
    }
}
