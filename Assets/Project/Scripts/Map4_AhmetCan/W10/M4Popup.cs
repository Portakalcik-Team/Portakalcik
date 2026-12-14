using UnityEngine;                                                          // Unity'nin temel sınıfları
using TMPro;                                                                // TextMeshPro sınıfları (TMP_Text için)

// Dünyada yükselen "+3" / "-3" yazısı: bir saniyede yükselir, solar ve kendini siler.
public class M4Popup : MonoBehaviour                                        // M4Popup prefab'ına eklenen script
{
    // ne kadar hızlı yükselir, ne kadar yaşar
    [SerializeField] private float riseSpeed = 1.5f;                        // Saniyede kaç metre yükselir
    [SerializeField] private float lifetime = 1f;                           // Kaç saniye sonra kaybolur

    private TMP_Text text;                                                  // Bu nesnedeki 3D yazı
    private float age;     // göründüğünden beri geçen saniye               // Her kopya 0'dan başlar

    void Awake()                                                            // Instantiate'in içinde, Show'dan önce çalışır
    {
        // yazıyı şimdi bul: Show çağrıldığında hazır olsun
        text = GetComponent<TMP_Text>();                                    // Start'ta bulsaydık Show önce çalışır, text null olurdu
    }

    void Start()                                                            // İlk karesinden hemen önce bir kez çalışır
    {
        // kameraya dön: kameraya tutulan bir tabela gibi
        transform.rotation = Camera.main.transform.rotation;                // Kamerayla aynı dönüş → yazıyı karşıdan okuruz
    }

    // kopyayı yapan script hemen bunu çağırır
    public void Show(string message)                                        // Mesajı yaz, rengi prefab'daki gibi kalsın
    {
        text.text = message;                                                // "+3" gibi bir yazı
    }

    // kayıp gibi başka anlamlar için başka renk
    public void Show(string message, Color color)                           // Mesaj ve renk birlikte (ör. kırmızı "-3")
    {
        text.text = message;                                                // Yazıyı koy
        text.color = color;                                                 // Rengini değiştir
    }

    // birinci şahısta yük kafamızda, görünmüyor: kutlama gözün önünde olsun
    public static Vector3 InFrontOfEyes(float distance)                     // Teslim ve çarpma noktası buradan alınır
    {
        Transform eye = Camera.main.transform;                              // MainCamera etiketli kamera = oyuncunun gözü
        return eye.position + eye.forward * distance;                       // Baktığımız yönde distance metre ileride
    }

    void Update()                                                           // Her karede çalışır
    {
        age += Time.deltaTime;                                              // Bir kare daha yaşlandı

        // yüksel, sol, sonra kendini sil
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;      // Saniyede riseSpeed metre yukarı; bu karenin payı
        text.alpha = 1f - age / lifetime;                                   // Yaş 0 → tam görünür, yaş 1 → görünmez
        if (age >= lifetime) Destroy(gameObject);                           // Ömrü dolduysa sahneden kaldır
    }
}
