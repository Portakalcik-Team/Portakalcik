using UnityEngine;

// Tasarım dökümanı 2.1: sol tıkla fırlatılan portakal. Hızı ~15 m/s, çapı 0.2 m, her isabet 3 hasar.
// Iskalanan portakal kaybolur (geri toplanamaz).
public class Map7_OrangeShot : MonoBehaviour
{
    public const int HitDamage = 3;
    private const float Speed = 15f;
    private const float Gravity = 1.2f;   // hafif düşüş: düz ama gerçekçi
    private const float Lifetime = 4f;

    private Vector3 velocity;
    private Transform owner;
    private float age;

    public static float ShotSpeed { get { return Speed; } }

    public static Map7_OrangeShot Spawn(Vector3 position, Vector3 direction, Transform owner)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Map7_OrangeShot";
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.2f;
        Destroy(go.GetComponent<Collider>());   // çarpma kontrolü elle yapılır (hızlı mermi içinden geçmesin)
        go.GetComponent<Renderer>().sharedMaterial = Map7_ThrownFruit.FruitMaterial(Map7_FruitType.Portakal);

        Map7_OrangeShot shot = go.AddComponent<Map7_OrangeShot>();
        shot.velocity = direction.normalized * Speed;
        shot.owner = owner;
        return shot;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age > Lifetime) { Destroy(gameObject); return; }

        velocity += Vector3.down * Gravity * dt;
        Vector3 step = velocity * dt;
        float dist = step.magnitude;
        if (dist <= 0f) return;

        RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.12f, step / dist, dist, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit h in hits)
        {
            if (owner != null && h.transform.IsChildOf(owner)) continue;

            Map7_Monster monster = h.collider.GetComponentInParent<Map7_Monster>();
            if (monster != null)
            {
                if (monster.Dead) continue;
                monster.TakeDamage(HitDamage, h.point == Vector3.zero ? transform.position : h.point);
                Destroy(gameObject);
                return;
            }

            if (!h.collider.isTrigger)
            {
                // Duvara veya zemine çarptı: ıskalandı, portakal kaybolur
                Map7_AudioManager.HitBurst(transform.position + step.normalized * h.distance);
                Destroy(gameObject);
                return;
            }
        }

        transform.position += step;
    }
}
