using UnityEngine;

// Yeşil teslim alanı: kargo taşıyan oyuncu girince kargoyu alır.
// W07: skoru artık Map5Round tutuyor; alan sadece puanı ona verir.
// W10: teslimi kutlar: ses, altın patlama ve yükselen "+puan" yazısı.
public class Map5DeliveryZone : MonoBehaviour
{
    // W07: skoru artık Round tutuyor
    [SerializeField] private Map5Round round;

    // W10: bir ses, bir parçacık patlaması, yükselen bir yazı
    [SerializeField] private AudioClip deliverSound;
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Map5Popup popupPrefab;

    private AudioSource speaker;   // W10: bu nesnenin hoparlörü

    void Start()
    {
        speaker = GetComponent<AudioSource>();   // W10
    }

    void OnTriggerEnter(Collider other)
    {
        // Kim? Kargo taşıyan oyuncu
        Map5PlayerCarry carry = other.GetComponent<Map5PlayerCarry>();
        if (carry == null) return;
        if (!carry.IsCarrying()) return;

        // Yap: kargoyu al, puanını Round'a ver
        Map5Cargo cargo = carry.HandOver();
        int points = cargo.Points();
        round.AddPoints(points);

        // W10: kargonun olduğu yerde kutla
        Vector3 spot = cargo.transform.position;
        speaker.PlayOneShot(deliverSound);
        Instantiate(burstPrefab, spot, Quaternion.identity);
        Map5Popup popup = Instantiate(popupPrefab, spot, Quaternion.identity);
        popup.Show("+" + points);

        // En son: kargoyu sahneden sil (yerini yukarıda kullandık)
        Destroy(cargo.gameObject);
    }
}
