using UnityEngine;

// Seviye 9: oyuncunun canı — 100 HP (döküman 2.4), değer haritalar arası taşınır (Map9Session)
// Bitince Map9Round ölüm kuralını uygular: Seviye 8'e dönüş
public class Map9Health : MonoBehaviour
{
    [SerializeField] private AudioClip hitSound;   // canavar vurunca (Hafta 10)

    private AudioSource voice;   // oyuncunun hoparlörü

    void Awake()
    {
        voice = GetComponent<AudioSource>();
    }

    // canavarlar bunu çağırır
    public void TakeDamage(int damage)
    {
        if (Map9Session.Health <= 0) return;   // zaten öldü
        Map9Session.Damage(damage);
        voice.pitch = 1f;
        voice.PlayOneShot(hitSound);   // gözü kapalı da anlaşılsın
        if (Map9Session.Health <= 0 && Map9Round.Current != null) Map9Round.Current.PlayerDied();
    }
}
