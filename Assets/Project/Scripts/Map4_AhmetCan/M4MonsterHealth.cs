using System.Collections;
using UnityEngine;

// Canavarın canı (tasarım dökümanı 3.2, Seviye 4: Diken 9, Yarasa 12, Tilki 18).
// Hasar vurulan bölgeye göre (M4HitZone): kafa 6, gövde 3, kol/bacak 2. Kafa isabeti 0.5 sn sersemletir.
// Vurulunca kırmızı parlar, isabet yerinde hasar yazısı çıkar ve vuranın peşine düşer;
// can bitince devrilip yere batar, oyuncu can × 10 puan alır.
// AI NOTU: Map4'e özel ama genel: kopyalayıp önekini değiştirerek kullanabilirsin. Canı dökümandaki formülle ver
//          (TypeBase + (seviye − 1) × TypeGrowth); puan HP × 10. Bölgesel hasar için M4Hitboxes + M4HitZone ile birlikte kullan.
public class M4MonsterHealth : MonoBehaviour                                // Canavarın köküne eklenir
{
    [SerializeField] private int maxHealth = 9;
    [SerializeField] private M4Popup popupPrefab;                           // Hasar ("KAFA! -6") ve ölünce puan ("+90") yazısı
    [SerializeField] private float headStun = 0.5f;                         // Kafa isabetinde sersemleme (sn)

    public int Health { get; private set; }
    public bool Dead => Health <= 0;

    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private float flash;

    void Start()
    {
        Health = maxHealth;
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    public void Hit(int damage) => Hit(damage, M4HitZone.Zone.Body, transform.position + Vector3.up * 1.5f);

    public void Hit(int damage, M4HitZone.Zone zone, Vector3 point)
    {
        if (Dead) return;
        Health = Mathf.Max(0, Health - damage);
        flash = zone == M4HitZone.Zone.Head ? 1.5f : 1f;                    // Kafa isabeti daha güçlü parlar
        ShowDamage(damage, zone, point);
        M4MonsterAI ai = GetComponent<M4MonsterAI>();
        M4MonsterVoice voice = GetComponent<M4MonsterVoice>();
        if (Health > 0)
        {
            if (ai != null) ai.Alert();                                     // Vurulan canavar seni arar
            if (ai != null && zone == M4HitZone.Zone.Head) ai.Stun(headStun);   // Kafa: sersemler, saldırısı yarıda kalır
            if (voice != null) voice.Hurt();
            return;
        }

        int points = maxHealth * 10;                                        // Canavar puanı = HP × 10
        M4Session.AddScore(points);
        if (popupPrefab != null)
        {
            M4Popup popup = Instantiate(popupPrefab, transform.position + Vector3.up * 2f, Quaternion.identity);
            popup.Show("+" + points, new Color(1f, 0.65f, 0.1f));
        }
        if (voice != null) voice.Die();
        if (ai != null) ai.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (M4Footsteps f in GetComponentsInChildren<M4Footsteps>()) f.enabled = false;
        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.SetFloat("Speed", 0f);
        StartCoroutine(Fall());
    }

    // İsabet yerinde yükselen yazı: kafa sarı "KAFA! -6", gövde turuncu "-3", kol/bacak gri "-2".
    private void ShowDamage(int damage, M4HitZone.Zone zone, Vector3 point)
    {
        if (popupPrefab == null) return;
        M4Popup popup = Instantiate(popupPrefab, point + Vector3.up * 0.3f, Quaternion.identity);
        switch (zone)
        {
            case M4HitZone.Zone.Head: popup.Show("KAFA! -" + damage, new Color(1f, 0.9f, 0.2f)); break;
            case M4HitZone.Zone.Limb: popup.Show("-" + damage, new Color(0.8f, 0.8f, 0.8f)); break;
            default: popup.Show("-" + damage, new Color(1f, 0.55f, 0.2f)); break;
        }
    }

    void LateUpdate()
    {
        if (flash <= 0f || renderers == null) return;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
        Color tint = Color.Lerp(Color.white, new Color(1f, 0.15f, 0.1f), Mathf.Min(1f, flash));   // dokunun rengi kırmızıya çalar
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            if (flash <= 0f) { r.SetPropertyBlock(null); continue; }        // bitti: malzemenin kendi rengine dön
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", tint);
            block.SetColor("_Color", tint);
            r.SetPropertyBlock(block);
        }
    }

    // Yana devrilir, bir süre yatar, sonra yere batıp kaybolur.
    private IEnumerator Fall()
    {
        Quaternion start = transform.rotation;
        Quaternion down = start * Quaternion.Euler(0f, 0f, Random.value < 0.5f ? 85f : -85f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            transform.rotation = Quaternion.Slerp(start, down, t * t);
            yield return null;
        }
        yield return new WaitForSeconds(2.5f);
        Vector3 from = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
        {
            transform.position = from + Vector3.down * (1.5f * t);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
