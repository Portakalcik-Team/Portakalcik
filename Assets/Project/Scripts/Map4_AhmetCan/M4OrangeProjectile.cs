using UnityEngine;

// Fırlatılan portakal: hafif kavis çizerek uçar. Canavarın isabet bölgesine (M4HitZone) değerse bölgeye göre hasar
// verir (kafa 6, gövde 3, kol/bacak 2); neye çarparsa çarpsın ezilip kaybolur (ıskalanan portakal tekrar toplanamaz).
[RequireComponent(typeof(Rigidbody))]
public class M4OrangeProjectile : MonoBehaviour                             // Portakal mermisi prefab'ına eklenir
{
    [SerializeField] private float gravityScale = 0.35f;                    // Gerçek yerçekiminin bu kadarı: 9 m'de ~20 cm düşer
    [SerializeField] private float lifeTime = 4f;
    [SerializeField] private ParticleSystem splatPrefab;                    // Portakal suyu sıçraması
    [SerializeField] private AudioClip[] splatSounds;
    [SerializeField] private AudioClip headSound;                           // Kafaya isabette ek "tok" ses
    [SerializeField] private UnityEngine.Audio.AudioMixerGroup output;

    private Rigidbody rb;
    private int damage;
    private bool done;

    public void Launch(Vector3 velocity, int hitDamage, Collider[] ignore)
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.onUnitSphere * 8f;
        damage = hitDamage;
        Collider mine = GetComponent<Collider>();
        if (ignore != null) foreach (Collider c in ignore) if (c != null) Physics.IgnoreCollision(mine, c);
        Destroy(gameObject, lifeTime);
    }

    void FixedUpdate()
    {
        if (rb != null) rb.AddForce(Physics.gravity * gravityScale, ForceMode.Acceleration);
    }

    // Canavarın isabet bölgeleri tetikleyici collider'dır; duvar, zemin, kasa normal collider.
    // Portakal ilk hangi bölgeye değdiyse o sayılır (kolun arkasındaki gövdeye atılan portakal kola çarpar).
    void OnTriggerEnter(Collider other)
    {
        M4HitZone zone = other.GetComponent<M4HitZone>();
        if (zone != null && zone.owner != null) { Splat(zone.owner, zone.zone); return; }
        M4MonsterHealth monster = other.GetComponentInParent<M4MonsterHealth>();
        if (monster != null) Nearest(monster);                              // canavarın dış kutusu: içindeki en yakın bölge
    }

    void OnCollisionEnter(Collision collision)
    {
        M4MonsterHealth monster = collision.collider.GetComponentInParent<M4MonsterHealth>();
        if (monster != null) Nearest(monster);                              // canavarın katı bir parçası
        else Splat(null, M4HitZone.Zone.Body);                              // duvar, zemin, kasa: ıska
    }

    // Dış kutuya ya da katı parçaya çarptıysa: o canavarın portakala en yakın bölgesi (bölgesi yoksa gövde).
    // Bölge kutusunun içindeyse uzaklık 0'dır; eşitlikte kafa > kol/bacak > gövde. Bölgeye değmeden geçebilir: o
    // zaman bir sonraki temasta yine bakılır (en fazla 0.5 m uzaktaki bölge sayılır).
    private void Nearest(M4MonsterHealth monster)
    {
        if (done || monster.Dead) return;
        M4HitZone best = null;
        float bestDistance = float.MaxValue;
        foreach (M4HitZone z in monster.GetComponentsInChildren<M4HitZone>())
        {
            Collider c = z.GetComponent<Collider>();
            if (c == null || !c.enabled) continue;
            float d = Vector3.Distance(c.ClosestPoint(transform.position), transform.position);
            if (d < bestDistance - 0.01f || (d < bestDistance + 0.01f && best != null && Rank(z.zone) > Rank(best.zone)))
            {
                best = z;
                bestDistance = d;
            }
        }
        if (best == null) Splat(monster, M4HitZone.Zone.Body);                // bölgesi kurulmamış eski canavar
        else if (bestDistance <= 0.5f) Splat(monster, best.zone);
    }

    private static int Rank(M4HitZone.Zone zone) => zone == M4HitZone.Zone.Head ? 2 : zone == M4HitZone.Zone.Limb ? 1 : 0;

    private void Splat(M4MonsterHealth monster, M4HitZone.Zone zone)
    {
        if (done) return;
        done = true;
        if (monster != null) monster.Hit(M4HitZone.Damage(zone, damage), zone, transform.position);
        if (splatPrefab != null) Instantiate(splatPrefab, transform.position, Quaternion.identity);
        if (splatSounds != null && splatSounds.Length > 0)
        {
            // portakal hemen yok olduğu için ses ayrı, kısa ömürlü bir hoparlörden çalar
            GameObject go = new GameObject("PortakalEzilme");
            go.transform.position = transform.position;
            AudioSource s = go.AddComponent<AudioSource>();
            s.spatialBlend = 1f;
            s.minDistance = 2f;
            s.maxDistance = 25f;
            s.pitch = Random.Range(0.9f, 1.15f);
            s.outputAudioMixerGroup = output;
            s.PlayOneShot(splatSounds[Random.Range(0, splatSounds.Length)]);
            if (monster != null && zone == M4HitZone.Zone.Head && headSound != null) s.PlayOneShot(headSound, 0.9f);
            Destroy(go, 1.5f);
        }
        Destroy(gameObject);
    }
}
