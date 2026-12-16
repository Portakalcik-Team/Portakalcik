using UnityEngine;

public class Map0DeliveryZone : MonoBehaviour
{
    [SerializeField] private Map0Round round; // puanı tutan tur
    [SerializeField] private AudioClip deliverSound;
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Map0Popup popupPrefab;

    private AudioSource speaker;

    void Start()
    {
        speaker = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Kim? kargo taşıyan oyuncu
        Map0PlayerCarry carry = other.GetComponent<Map0PlayerCarry>();
        if (carry == null) return;
        if (!carry.IsCarrying()) return;

        // Yap: kargoyu al ve teslim et
        Map0Cargo cargo = carry.HandOver();
        int points = cargo.Points();
        round.AddPoints(points);
        Vector3 spot = cargo.transform.position; // kargonun olduğu yerde kutla
        if (speaker != null && deliverSound != null) speaker.PlayOneShot(deliverSound);
        if (burstPrefab != null) Instantiate(burstPrefab, spot, Quaternion.identity);
        if (popupPrefab != null)
        {
            Map0Popup popup = Instantiate(popupPrefab, spot, Quaternion.identity);
            popup.Show("+" + points);
        }
        Destroy(cargo.gameObject);
    }
}
