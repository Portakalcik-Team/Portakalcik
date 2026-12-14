using UnityEngine;                                                          // Unity'nin temel sınıfları

// Oyuncunun taşıdığı meyve yükü: puan biriktirir, ağırlık kütleyi artırır.
public class M4PlayerLoad : MonoBehaviour                                   // Oyuncuya eklenen yük taşıma scripti
{
    [SerializeField] private AudioClip pickupSound;   // yeni (W10)         // Meyve alınınca çalan kısa blip

    private Rigidbody rb;                                                   // Oyuncunun fizik bedeni
    private float baseMass;   // eller boşken kütle                         // Yük yokken oyuncunun kütlesi
    private int points;       // taşınan puan                               // Şu an taşınan toplam puan
    private float weight;     // taşınan ağırlık                            // Şu an taşınan toplam ağırlık
    private M4PlayerAnimator anim;   // yeni (W09): yükü gövde gösterir     // Ağır yürüyüşü açıp kapatacak script
    private AudioSource voice;       // yeni (W10): oyuncunun hoparlörü     // Oyuncunun kendi sesleri buradan çıkar

    void Awake()                                                            // Nesne oluşturulunca, Start'tan önce çalışır
    {
        rb = GetComponent<Rigidbody>();                                     // Kendi Rigidbody bileşenini bul
        baseMass = rb.mass;                                                 // Başlangıç kütlesini hatırla
        anim = GetComponent<M4PlayerAnimator>();                            // Aynı nesnedeki animasyon scripti; yoksa null
        voice = GetComponent<AudioSource>();                                // Aynı nesnedeki Audio Source; yoksa null
    }

    public void Add(M4FruitType type)                                       // Bir meyve toplanınca meyve çağırır
    {
        points += type.Points();                                            // Meyvenin puanını taşınan puana ekle
        weight += type.Weight();                                            // Meyvenin ağırlığını taşınan ağırlığa ekle
        rb.mass = baseMass + weight;   // ağır yük = daha zayıf zıplama     // Kütleyi artır; aynı zıplama gücü daha az yükseltir
        if (anim != null) anim.SetCarrying(true);                           // Gövde ağır yürüsün: "elimde yük var"
        if (voice != null) voice.PlayOneShot(pickupSound);                  // yeni (W10): kısa bir blip, öncekinin üstüne çalar
        Debug.Log("Toplandı! +" + type.Points() + "  Taşınan: " + points + "  Kütle: " + rb.mass); // Konsola toplanan puanı, taşınanı ve kütleyi yaz
    }

    // tehlike çarpınca: taşınan her şey düşer, kaybedilen puanı söyler
    public int DropAll()                                                    // Tehlike (diken böceği) çağırır
    {
        int lost = points;                                                  // yeni (W10): kaybı hatırla, tehlike "-3" göstersin
        if (lost == 0) return 0;                                            // Taşınan bir şey yoksa yapacak şey yok
        Debug.Log("Yük düştü! -" + lost);                                   // Konsola kaybedilen puanı yaz
        Clear();                                                            // Yükü sıfırla
        return lost;                                                        // Kaybedilen puanı çağırana ver
    }

    // çıkış bölgesi bunu çağırır: puanı teslim eder
    public int HandOver()                                                   // Çıkış bölgesi çağırır
    {
        int delivered = points;                                             // Teslim edilecek puanı kaydet
        Clear();                                                            // Yükü sıfırla (eller boşalır)
        return delivered;                                                   // Teslim edilen puanı çağırana ver
    }

    private void Clear()                                                    // Yükü sıfırlayan yardımcı fonksiyon
    {
        points = 0;                                                         // Taşınan puanı sıfırla
        weight = 0f;                                                        // Taşınan ağırlığı sıfırla
        rb.mass = baseMass;   // yine hafif                                 // Kütleyi başlangıç değerine döndür
        if (anim != null) anim.SetCarrying(false);                          // Gövde yine hafif yürüsün
    }
}
