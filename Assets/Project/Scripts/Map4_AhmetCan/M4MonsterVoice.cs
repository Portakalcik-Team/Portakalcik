using UnityEngine;

// Canavar sesi: gezinirken ara ara hırlar, oyuncuyu fark edince bağırır, saldırırken saldırı sesi çıkarır.
// Ses 3B'dir: sisin içinde görmeden önce duyarsın. M4MonsterAI, fark etme ve saldırı anlarında çağırır.
// AI NOTU: Kendi canavar yapay zekân Spotted/Attacked/Hurt/Die/Tick'i çağırırsa aynen çalışır; kopyalayıp önekini değiştir.
public class M4MonsterVoice : MonoBehaviour                                 // Canavarın köküne eklenir
{
    [SerializeField] private AudioSource source;                            // Canavarın ağzındaki hoparlör (3B)
    [SerializeField] private AudioClip[] idle;                              // Gezinirken hırıltı
    [SerializeField] private AudioClip[] spot;                              // Oyuncuyu fark edince
    [SerializeField] private AudioClip[] attack;                            // Vururken
    [SerializeField] private Vector2 idleGap = new Vector2(4f, 9f);         // İki hırıltı arası saniye
    [SerializeField] private float chaseGapFactor = 0.5f;                   // Kovalarken daha sık hırlar
    [SerializeField] private Vector2 pitch = new Vector2(0.95f, 1.05f);     // İri canavar için düşük perde

    private float nextIdle;

    void Start()
    {
        nextIdle = Time.time + Random.Range(1f, idleGap.y);                 // Hepsi aynı anda hırlamasın
    }

    // M4MonsterAI her kare çağırır: sırası geldiyse hırla.
    public void Tick(bool chasing)
    {
        if (Time.time < nextIdle) return;
        float factor = chasing ? chaseGapFactor : 1f;
        nextIdle = Time.time + Random.Range(idleGap.x, idleGap.y) * factor;
        if (source != null && !source.isPlaying) Play(idle, 0.8f);
    }

    public void Spotted()
    {
        Play(spot, 1f);
        nextIdle = Time.time + idleGap.x;                                   // Bağırdıktan hemen sonra hırlamasın
    }

    public void Attacked() => Play(attack, 1f);

    public void Hurt() => Play(attack, 0.9f);                               // Portakal yedi

    public void Die()                                                       // Son çığlık: fark etme sesi, daha boğuk
    {
        Play(spot, 1f);
        if (source != null) source.pitch *= 0.7f;
        enabled = false;
    }

    private void Play(AudioClip[] clips, float volume)
    {
        if (source == null || clips == null || clips.Length == 0) return;
        source.pitch = Random.Range(pitch.x, pitch.y);
        source.clip = clips[Random.Range(0, clips.Length)];
        source.volume = volume;
        source.Play();                                                      // Play: yeni ses eskisini keser, üst üste binmez
    }
}
