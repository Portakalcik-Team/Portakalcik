using UnityEngine;

// A flying tangerine: hurts a monster, bursts on anything solid.
public class Map2_ThrownFruit : MonoBehaviour
{
    [SerializeField] private int damage = 3;          // the balance sheet's tangerine damage
    [SerializeField] private float lifetime = 4f;     // thrown into the sky? gone after this
    [SerializeField] private float gravity = 2f;      // the world has 9.81: that fell far below the crosshair
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Color burstColor = new Color(1f, 0.6f, 0.15f);

    private Rigidbody rb;
    private bool used;   // a monster has two colliders: count only the first touch

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void Awake()
    {
        // our own, softer gravity (below): a light curve, always a little under the crosshair
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
    }

    void FixedUpdate()
    {
        rb.AddForce(Vector3.down * gravity, ForceMode.Acceleration);
    }

    // the part of a monster that hurts us is a trigger...
    void OnTriggerEnter(Collider other)
    {
        // ...but so are trees and the exit: fly through those
        Map2_MonsterHealth monster = other.GetComponentInParent<Map2_MonsterHealth>();
        if (monster != null) Splat(monster);
    }

    // walls, the floor, a monster's shell
    void OnCollisionEnter(Collision hit)
    {
        Splat(hit.collider.GetComponentInParent<Map2_MonsterHealth>());
    }

    void Splat(Map2_MonsterHealth monster)   // null = only a wall
    {
        if (used) return;
        used = true;

        if (monster != null) monster.Hurt(damage, transform.position);

        ParticleSystem burst = Instantiate(burstPrefab, transform.position, Quaternion.identity);
        ParticleSystem.MainModule main = burst.main;
        main.startColor = burstColor;
        burst.Emit(12);
        Destroy(gameObject);
    }
}
