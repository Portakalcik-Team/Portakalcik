using UnityEngine;
using UnityEngine.Audio;

// Seviye 9: fırlatılan portakal — hafif kavisle uçar; ilk değdiği şeye göre:
//   canavarın bölgesi (Map9HitZone) → bölgeye göre hasar (kafa 6 · gövde 3 · kol/bacak 2)
//   duvar, zemin, ağaç → ıska: ezilir, kaybolur (ıskalanan portakal tekrar toplanamaz)
// Fizik yerine her karede küre süpürmesi (SphereCast): hızlı mermi ince duvarın içinden geçmez
public class Map9OrangeShot : MonoBehaviour
{
    [SerializeField] private float gravityScale = 0.35f;   // gerçek yerçekiminin bu kadarı: 10 m'de ~20 cm düşer
    [SerializeField] private float radius = 0.1f;          // 0.2 m çaplı küre (döküman 7)
    [SerializeField] private float lifeTime = 4f;
    [SerializeField] private ParticleSystem splatPrefab;   // portakal suyu
    [SerializeField] private AudioClip splatSound;
    [SerializeField] private AudioClip headSound;          // kafaya isabette "tok"
    [SerializeField] private AudioMixerGroup output;

    private Vector3 velocity;
    private Transform shooter;   // kendi oyuncumuza çarpmasın
    private float age;

    public void Launch(Vector3 from, Vector3 startVelocity, Transform owner)
    {
        transform.position = from;
        velocity = startVelocity;
        shooter = owner;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age > lifeTime) { Destroy(gameObject); return; }

        velocity += Physics.gravity * gravityScale * Time.deltaTime;
        Vector3 step = velocity * Time.deltaTime;
        transform.Rotate(720f * Time.deltaTime, 0f, 0f, Space.Self);   // dönerek uçsun

        // bu karede gideceği yolda ilk neye değiyor?
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, radius, step.normalized, step.magnitude, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (shooter != null && hit.transform.IsChildOf(shooter)) continue;   // atan kişi
            Map9HitZone zone = hit.collider.GetComponent<Map9HitZone>();
            if (zone != null && zone.owner != null && !zone.owner.Dead)
            {
                Vector3 point = hit.distance > 0f ? hit.point : transform.position;
                zone.owner.Hit(zone.zone, point);
                Splat(point, zone.zone == Map9HitZone.Zone.Kafa);
                return;
            }
            if (hit.collider.isTrigger) continue;   // saldırı alanı, ağaç alanı, çıkış: içinden geçer
            Splat(hit.distance > 0f ? hit.point : transform.position, false);   // ıska
            return;
        }
        transform.position += step;
    }

    private void Splat(Vector3 point, bool head)
    {
        if (splatPrefab != null) Instantiate(splatPrefab, point, Quaternion.identity);
        // portakal hemen yok olur: ses ayrı, kısa ömürlü bir hoparlörden
        GameObject go = new GameObject("M9_Ezilme");
        go.transform.position = point;
        AudioSource s = go.AddComponent<AudioSource>();
        s.spatialBlend = 1f;
        s.minDistance = 2f;
        s.maxDistance = 25f;
        s.pitch = Random.Range(0.9f, 1.15f);
        s.outputAudioMixerGroup = output;
        if (splatSound != null) s.PlayOneShot(splatSound);
        if (head && headSound != null) s.PlayOneShot(headSound, 0.9f);
        Destroy(go, 1.5f);
        Destroy(gameObject);
    }
}
