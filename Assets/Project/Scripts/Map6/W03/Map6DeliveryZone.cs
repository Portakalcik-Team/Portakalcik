using UnityEngine;

// Yeşil teslimat alanına kargo getirildiğinde kargoyu kabul eder, puanı Map6Round'a bildirir ve kutlama yapar
public class Map6DeliveryZone : MonoBehaviour
{
    [Header("Raunt Yöneticisi Özelliği")]
    [SerializeField] private Map6Round round = null;

    [Header("Teslimat Geri Bildirim Özelliği")]
    [SerializeField] private AudioClip deliverSound = null;
    [SerializeField] private ParticleSystem burstPrefab = null;
    [SerializeField] private Map6Popup popupPrefab = null;

    private AudioSource speaker;

    void Start()
    {
        speaker = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Gelen nesnede veya ebeveyninde Map6PlayerCarry ara
        Map6PlayerCarry carry = other.GetComponent<Map6PlayerCarry>();
        if (carry == null) carry = other.GetComponentInParent<Map6PlayerCarry>();

        if (carry == null) return;
        if (!carry.IsCarrying()) return;

        // Kargoyu teslim al, puanı raunt yöneticisine gönder
        Map6Cargo cargo = carry.HandOver();
        if (cargo != null)
        {
            int points = cargo.Points();
            if (round != null)
            {
                round.AddPoints(points);
            }

            // Hafta 10: Kargo konumunda ses, parçacık patlaması ve yükselen "+puan" metni
            Vector3 spot = cargo.transform.position;
            if (speaker != null && deliverSound != null)
            {
                speaker.PlayOneShot(deliverSound);
            }
            if (burstPrefab != null)
            {
                Instantiate(burstPrefab, spot, Quaternion.identity);
            }
            if (popupPrefab != null)
            {
                Map6Popup popup = Instantiate(popupPrefab, spot, Quaternion.identity);
                popup.Show("+" + points);
            }

            Destroy(cargo.gameObject);
            Debug.Log("Delivered! +" + points);
        }
    }
}
