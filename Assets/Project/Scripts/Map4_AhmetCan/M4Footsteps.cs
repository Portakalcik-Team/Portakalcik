using UnityEngine;

// Adım sesi: nesne yerde yürüdükçe her 'stride' metrede bir adım çalar. Hareket nasıl yapılırsa yapılsın
// (Rigidbody ya da transform) yatay yer değiştirmeyi ölçer; oyuncuda da canavarda da aynı script.
// AI NOTU: Genel bileşen: oyuncuya da canavara da eklenir, hareket yöntemine bakmaz. Kopyalayıp kendi sesini ver.
public class M4Footsteps : MonoBehaviour                                    // Oyuncuya ya da canavarın köküne eklenir
{
    [SerializeField] private AudioSource source;                            // Adımların çaldığı hoparlör
    [SerializeField] private AudioClip[] clips;                             // Sırayla değil, art arda aynısı gelmeyecek şekilde rastgele
    [SerializeField] private float stride = 0.9f;                           // İki adım arası metre
    [SerializeField] private float volume = 0.7f;
    [SerializeField] private Vector2 pitch = new Vector2(0.92f, 1.08f);     // Her adımda perde biraz değişir
    [SerializeField] private bool needsGround;                              // Oyuncu: havadayken (zıplarken) adım yok
    [SerializeField] private float groundCheck = 1.2f;                      // Kökten aşağı ne kadar bakılır

    private Vector3 last;
    private float walked;
    private int previous = -1;

    void OnEnable()
    {
        last = transform.position;
        walked = stride * 0.5f;                                             // Yürümeye başlayınca ilk adım çabuk gelsin
    }

    void Update()
    {
        Vector3 now = transform.position;
        Vector3 moved = now - last;
        moved.y = 0f;
        last = now;
        if (source == null || clips == null || clips.Length == 0) return;
        if (needsGround && !Physics.Raycast(now + Vector3.up * 0.1f, Vector3.down, groundCheck, ~0, QueryTriggerInteraction.Ignore)) return;

        float d = moved.magnitude;
        if (d < 0.0005f || d > 2f) { if (d > 2f) walked = 0f; return; }   // Durdu ya da ışınlandı (düşüş, yeniden doğma)
        walked += d;
        if (walked < stride) return;
        walked -= stride;
        PlayStep(1f);
    }

    // Tek adım çalar (zıplama scripti inişte daha yüksek sesle çağırır).
    public void PlayStep(float loudness)
    {
        if (source == null || clips == null || clips.Length == 0) return;
        walked = 0f;
        int i = Random.Range(0, clips.Length);
        if (clips.Length > 1 && i == previous) i = (i + 1) % clips.Length;
        previous = i;
        source.pitch = Random.Range(pitch.x, pitch.y);
        source.PlayOneShot(clips[i], volume * loudness);
    }
}
