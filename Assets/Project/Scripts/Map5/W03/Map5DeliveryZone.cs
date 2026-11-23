using UnityEngine;

// Yeşil teslim alanı: kargo taşıyan oyuncu girince kargoyu alır.
// W07: skoru artık Map5Round tutuyor; alan sadece puanı ona verir.
public class Map5DeliveryZone : MonoBehaviour
{
    // W07: skoru artık Round tutuyor
    [SerializeField] private Map5Round round;

    void OnTriggerEnter(Collider other)
    {
        // Kim? Kargo taşıyan oyuncu
        Map5PlayerCarry carry = other.GetComponent<Map5PlayerCarry>();
        if (carry == null) return;
        if (!carry.IsCarrying()) return;

        // Yap: kargoyu al, puanını Round'a ver, sahneden sil
        Map5Cargo cargo = carry.HandOver();
        round.AddPoints(cargo.Points());
        Destroy(cargo.gameObject);
    }
}
