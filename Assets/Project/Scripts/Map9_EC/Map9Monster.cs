using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

// Seviye 9: canavarın canı — türü değerleri belirler (Map9MonsterStats)
// Vurulunca kırmızı parlar, yarası yazı olarak çıkar, vuranın peşine düşer; can bitince devrilir, yere batar,
// oyuncu can × 10 puan alır (döküman 5.1)
public class Map9Monster : MonoBehaviour
{
    [SerializeField] private Map9MonsterKind kind = Map9MonsterKind.Diken;
    [SerializeField] private Map9Popup popupPrefab;     // "KAFA! -6", "+170"
    [SerializeField] private AudioClip dieSound;
    [SerializeField] private AudioMixerGroup output;    // SFX: ses ayarındaki sürgüye bağlı

    public Map9MonsterKind Kind { get { return kind; } }
    public int MaxHealth { get { return Map9MonsterStats.Health(kind); } }
    public int Health { get; private set; }
    public bool Dead { get { return Health <= 0; } }
    public bool Stunned { get { return Time.time < stunnedUntil; } }
    public float StunnedUntil { get { return stunnedUntil; } }

    private float stunnedUntil;
    private float flash;   // 1 = tam kırmızı, 0 = kendi rengi
    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private Map9Enemy ai;

    void Awake()
    {
        Health = MaxHealth;
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        ai = GetComponent<Map9Enemy>();
    }

    // portakal bunu çağırır
    public void Hit(Map9HitZone.Zone zone, Vector3 point)
    {
        if (Dead) return;
        int damage = Map9HitZone.Damage(zone);
        Health = Mathf.Max(0, Health - damage);
        flash = zone == Map9HitZone.Zone.Kafa ? 1.5f : 1f;
        ShowDamage(damage, zone, point);

        if (Health > 0)
        {
            if (zone == Map9HitZone.Zone.Kafa) stunnedUntil = Time.time + 0.5f;   // sersemledi: başlamış saldırısı boşa gider
            if (ai != null) ai.Alert();                                             // vurulan canavar seni arar
            return;
        }
        Die();
    }

    private void Die()
    {
        int points = MaxHealth * 10;   // canavar puanı = HP × 10
        Map9Session.AddScore(points);
        if (Map9Round.Current != null) Map9Round.Current.MonsterKilled(points);
        if (popupPrefab != null)
        {
            Map9Popup popup = Instantiate(popupPrefab, transform.position + Vector3.up * 2.2f, Quaternion.identity);
            popup.Show("+" + points, new Color(1f, 0.65f, 0.1f));
        }
        PlayAt(dieSound, transform.position + Vector3.up);

        // artık kimseyi kovalamaz, vurmaz, vurulmaz
        if (ai != null) ai.enabled = false;
        foreach (MonoBehaviour b in GetComponentsInChildren<MonoBehaviour>())
            if (b != this) b.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.enabled = false;
        StartCoroutine(Fall());
    }

    // isabet yerinde yükselen yazı: kafa sarı, gövde turuncu, kol/bacak gri
    private void ShowDamage(int damage, Map9HitZone.Zone zone, Vector3 point)
    {
        if (popupPrefab == null) return;
        Map9Popup popup = Instantiate(popupPrefab, point + Vector3.up * 0.3f, Quaternion.identity);
        if (zone == Map9HitZone.Zone.Kafa) popup.Show("KAFA! -" + damage, new Color(1f, 0.9f, 0.2f));
        else if (zone == Map9HitZone.Zone.Uzuv) popup.Show("-" + damage, new Color(0.8f, 0.8f, 0.8f));
        else popup.Show("-" + damage, new Color(1f, 0.55f, 0.2f));
    }

    // vurulunca kısa bir kırmızı parlama: malzemeye dokunmadan, MaterialPropertyBlock ile
    void LateUpdate()
    {
        if (flash <= 0f) return;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
        Color tint = Color.Lerp(Color.white, new Color(1f, 0.15f, 0.1f), Mathf.Min(1f, flash));
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            if (flash <= 0f) { r.SetPropertyBlock(null); continue; }
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", tint);
            r.SetPropertyBlock(block);
        }
    }

    // yana devrilir, biraz yatar, yere batıp kaybolur
    private IEnumerator Fall()
    {
        Quaternion start = transform.rotation;
        Quaternion down = start * Quaternion.Euler(0f, 0f, Random.value < 0.5f ? 85f : -85f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            transform.rotation = Quaternion.Slerp(start, down, t * t);
            yield return null;
        }
        yield return new WaitForSeconds(2f);
        Vector3 from = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
        {
            transform.position = from + Vector3.down * (2f * t);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    // kısa ömürlü 3D hoparlör: canavar kaybolsa da ses biter
    private void PlayAt(AudioClip clip, Vector3 position)
    {
        if (clip == null) return;
        GameObject go = new GameObject("M9_Ses");
        go.transform.position = position;
        AudioSource s = go.AddComponent<AudioSource>();
        s.spatialBlend = 1f;
        s.minDistance = 2f;
        s.maxDistance = 30f;
        s.outputAudioMixerGroup = output;
        s.PlayOneShot(clip);
        Destroy(go, clip.length + 0.2f);
    }
}
