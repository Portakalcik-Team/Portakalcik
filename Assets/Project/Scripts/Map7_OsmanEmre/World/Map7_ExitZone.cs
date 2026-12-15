using UnityEngine;

// Map 7 çıkış bölgesi (W07 + W10): oyuncu süre bitmeden çıkışa ulaşınca kutlama patlaması üretir
// ve Map7_Round.EndRound(..., won: true) ile Level Complete bitişini tetikler.
public class Map7_ExitZone : MonoBehaviour
{
    [SerializeField] private Map7_Round round;

    public void Configure(Map7_Round r)
    {
        round = r;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (round == null) round = FindFirstObjectByType<Map7_Round>();
        if (round == null || round.IsOver()) return;

        Map7_AudioManager.CelebrateExit(transform.position);
        round.EndRound("Seviye tamamlandı!", true);
    }
}
