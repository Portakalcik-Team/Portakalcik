using UnityEngine;
using Unity.Cinemachine;

public class Map2_MonsterHit : MonoBehaviour
{
    [SerializeField] private int damage = 5;
    [SerializeField] private AudioClip hitSound;
    private CinemachineImpulseSource shake;   // null = no shake

    void Start()
    {
        // the Impulse Source on this same monster, if it has one
        shake = GetComponent<CinemachineImpulseSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Who? only the player
        if (!other.CompareTag("Player")) return;
        // Act: report the hit - health comes in a later week
        Debug.Log(name + " hit you for " + damage + " damage!");
        // ...and give the camera a short bump
        if (shake != null) shake.GenerateImpulse();
        // ...and the hand flinches (the collider may sit on a child, so look upwards too)
        Map2_PlayerAnimator anim = other.GetComponentInParent<Map2_PlayerAnimator>();
        if (anim != null) anim.Hit();
        // ...and we hear it, from the player's own speaker
        AudioSource voice = other.GetComponentInParent<AudioSource>();
        if (voice != null && hitSound != null) voice.PlayOneShot(hitSound);
    }
}
