using UnityEngine;

// Seviye 9: çıkış — oyuncu ulaşınca seviye biter (çıkış her zaman açık: kapı ya da anahtar yok)
public class Map9ExitZone : MonoBehaviour
{
    [SerializeField] private Map9Round round;
    // kutlama (Hafta 10): bir zil, bir parçacık patlaması, yükselen bir yazı
    [SerializeField] private AudioClip deliverSound;
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Map9Popup popupPrefab;

    private AudioSource speaker;

    void Start()
    {
        speaker = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Who? sadece canı olan: oyuncu
        if (other.GetComponent<Map9Health>() == null) return;

        // kutlama gözün olduğu yerde: kameranın 2.5 m önü
        Transform eye = Camera.main.transform;
        Vector3 spot = eye.position + eye.forward * 2.5f;
        speaker.PlayOneShot(deliverSound);
        Instantiate(burstPrefab, spot, Quaternion.identity);
        Map9Popup popup = Instantiate(popupPrefab, spot, Quaternion.identity);
        popup.Show("ÇIKIŞ!");

        round.ExitReached();   // zamanı durdurur, bilgi ekranını açar
    }
}
