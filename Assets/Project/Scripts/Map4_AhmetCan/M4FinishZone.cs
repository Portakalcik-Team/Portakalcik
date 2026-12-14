using UnityEngine;                                                          // Unity'nin temel sınıfları

public class M4FinishZone : MonoBehaviour                                   // Çıkış bölgesine eklenen script; puanı teslim alır
{
    // skoru artık Round tutuyor
    [SerializeField] private M4Round round;                                 // Sahnedeki Round nesnesi (Inspector'dan atanır)

    // yeni (W10): bir ses, bir parçacık patlaması, yükselen bir "+3"
    [SerializeField] private AudioClip deliverSound;                        // Teslimde çalan zil (deliver)
    [SerializeField] private ParticleSystem burstPrefab;                    // M4Burst prefab'ı: altın rengi patlama
    [SerializeField] private M4Popup popupPrefab;                           // M4Popup prefab'ı: yükselen puan yazısı

    private AudioSource speaker;   // yeni (W10): bu nesnede                // Çıkışın kendi hoparlörü

    void Start()                                                            // Oyun başlayınca bir kez çalışır
    {
        speaker = GetComponent<AudioSource>();                              // Aynı nesnedeki Audio Source'u bul
    }

    void OnTriggerEnter(Collider other)                                     // Bir şey bu tetikleyici (trigger) alana girince çalışır
    {
        M4PlayerLoad load = other.GetComponent<M4PlayerLoad>();             // Giren nesnede yük taşıyıcı bileşen var mı diye bak
        if (load == null) return;                                           // Yoksa oyuncu değildir, hiçbir şey yapma

        int delivered = load.HandOver();                                    // Oyuncunun taşıdığı puanı al (oyuncunun yükü sıfırlanır)
        if (delivered == 0) return;   // yeni (W10): boş elle kutlama yok   // Teslim edilecek bir şey yoksa sessiz kal
        round.AddPoints(delivered);                                         // Teslim edilen puanı Round'a ver; HUD gösterir

        // yeni (W10): göz neredeyse orada kutla
        Vector3 spot = M4Popup.InFrontOfEyes(3f);                           // Baktığımız yönde 3 m ileride
        speaker.PlayOneShot(deliverSound);                                  // Zil: bir kez, diğer seslerin üstüne
        Instantiate(burstPrefab, spot, Quaternion.identity);                // Patlamanın kopyası; oynar ve kendini siler
        M4Popup popup = Instantiate(popupPrefab, spot + Vector3.up * 0.5f,  // Yazının kopyası, patlamanın biraz üstünde
                                    Quaternion.identity);                   // Dönüş Start'ta kameraya göre ayarlanır
        popup.Show("+" + delivered);                                        // "+" ile sayıyı birleştir → "+3"
    }
}
