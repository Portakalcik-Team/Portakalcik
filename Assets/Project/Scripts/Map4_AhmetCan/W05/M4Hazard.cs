using UnityEngine;                                                          // Unity'nin temel sınıfları
using Unity.Cinemachine;                                                    // Cinemachine sınıfları (CinemachineImpulseSource için)

// Diken böceği oyuncuya değince kamerayı kısa bir an sarsar.
public class M4Hazard : MonoBehaviour                                       // Tehlikeye (diken böceği) eklenen script
{
    // yeni (W10): çarpma sesi ve kaybı gösteren kırmızı "-3"
    [SerializeField] private AudioClip hitSound;                            // Çarpınca çalan ses (hit)
    [SerializeField] private M4Popup popupPrefab;                           // M4Popup prefab'ı; yük düşerse kaybı yazar

    private CinemachineImpulseSource shake;   // null = sarsıntı yok        // Bu tehlikedeki sarsıntı kaynağı; yoksa null

    void Start()                                                            // Oyun başlayınca bir kez çalışır
    {
        // bu böcekteki Impulse Source, varsa
        shake = GetComponent<CinemachineImpulseSource>();                   // Aynı nesnedeki Impulse Source bileşenini bul
    }

    void OnTriggerEnter(Collider other)                                     // Bir şey tehlikenin tetikleyici alanına girince çalışır
    {
        // Who? sadece oyuncu (M4PlayerMove taşıyan)
        if (other.GetComponent<M4PlayerMove>() == null) return;            // Hareket scripti yoksa oyuncu değildir, çık

        // Act: taşınan yük düşer ve kameraya kısa bir tosluk ver
        Debug.Log(name + " oyuncuya çarptı!");                              // Konsola hangi tehlikenin çarptığını yaz
        M4PlayerLoad load = other.GetComponent<M4PlayerLoad>();             // Oyuncunun yük taşıyıcısını bul
        int lost = load != null ? load.DropAll() : 0;                       // Varsa taşıdığı tüm yükü düşür, kaybı al
        if (shake != null) shake.GenerateImpulse();                         // Sarsıntı kaynağı varsa kameraya tek bir darbe gönder

        // yeni (W10): oyuncunun hoparlöründen çarpma sesi (2D, hep duyulur)
        AudioSource voice = other.GetComponent<AudioSource>();              // Oyuncudaki Audio Source
        if (voice != null) voice.PlayOneShot(hitSound);                     // Bir kez, diğer seslerin üstüne
        // yük düştüyse kaybı gözün önünde kırmızıyla göster
        if (lost > 0 && popupPrefab != null)                                // Kaybedilen bir şey varsa
        {
            M4Popup popup = Instantiate(popupPrefab, M4Popup.InFrontOfEyes(3f), Quaternion.identity); // Yazının kopyası, 3 m ileride
            popup.Show("-" + lost, new Color(0.9f, 0.2f, 0.2f));            // "-3", kırmızı: bu bir kayıp
        }
    }
}
