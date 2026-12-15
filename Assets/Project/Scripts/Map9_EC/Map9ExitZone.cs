using UnityEngine;

// Seviye 9: çıkış — portakal teslim edilir, puanı Round'a ödenir
public class Map9ExitZone : MonoBehaviour
{
    // skoru artık Round tutuyor
    [SerializeField] private Map9Round round;
    // yeni: bir zil, bir parçacık patlaması, yükselen bir "+3" (Hafta 10)
    [SerializeField] private AudioClip deliverSound;
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Map9Popup popupPrefab;

    private AudioSource speaker;   // yeni: bu objenin hoparlörü

    void Start()
    {
        speaker = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Who? sadece eli olan: oyuncu
        Map9Carry carry = other.GetComponent<Map9Carry>();
        if (carry == null) return;

        // portakal yoksa çıkış kilitli
        if (!carry.IsCarrying())
        {
            Debug.Log("Çıkış kilitli: Portakal_01'deki portakalı getir!");
            return;
        }

        // Act: portakalı teslim al — puanı iki kez lazım, değişkende tut
        Map9Portakal portakal = carry.HandOver();
        int points = portakal.Points();

        // yeni: kutlama gözün olduğu yerde — birinci şahısta portakal başın üstünde, görünmez:
        // kameranın 2.5 m önü
        Transform eye = Camera.main.transform;
        Vector3 spot = eye.position + eye.forward * 2.5f;
        speaker.PlayOneShot(deliverSound);
        Instantiate(burstPrefab, spot, Quaternion.identity);
        Map9Popup popup = Instantiate(popupPrefab, spot, Quaternion.identity);
        popup.Show("+" + points);
        Destroy(portakal.gameObject);

        // en sona: 5. puanda Round zamanı durdurur — kutlama ondan önce başlasın
        round.AddPoints(points);
    }
}
