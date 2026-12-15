using UnityEngine;

// PLAYER'a ekle (Audio Source ile birlikte). Oyuncunun tüm sesleri buradan çalar.
// Her sesin yuvası Inspector'da: Project'ten ilgili sesi sürükle. Boş yuva sorun çıkarmaz, sadece ses çalmaz.
// Neden oyuncunun hoparlörü? Meyve ya da düşman yok olunca kendi hoparlörü de gider ve ses yarıda kesilir.
[RequireComponent(typeof(AudioSource))]
public class M1PlayerSound : MonoBehaviour
{
    [SerializeField] private AudioClip pickupSound;     // meyve / ağaç toplama
    [SerializeField] private AudioClip jumpSound;       // zıplama
    [SerializeField] private AudioClip throwSound;      // meyve fırlatma
    [SerializeField] private AudioClip hurtSound;       // düşman vurunca
    [SerializeField] private AudioClip enemyHitSound;   // fırlattığın meyve düşmana çarpınca
    [SerializeField] private AudioClip winSound;        // çıkışa varınca

    private AudioSource voice;

    void Awake()
    {
        voice = GetComponent<AudioSource>();
    }

    public void Pickup()   { Play(pickupSound, true); }
    public void Jump()     { Play(jumpSound, true); }
    public void Throw()    { Play(throwSound, true); }
    public void Hurt()     { Play(hurtSound, false); }
    public void EnemyHit() { Play(enemyHitSound, true); }
    public void Win()      { Play(winSound, false); }

    // varyPitch: her seferinde hafif farklı ses (sık duyulan sesler sıkmasın)
    void Play(AudioClip clip, bool varyPitch)
    {
        if (voice == null || clip == null) return;
        voice.pitch = varyPitch ? Random.Range(0.9f, 1.1f) : 1f;
        voice.PlayOneShot(clip);
    }
}
