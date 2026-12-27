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

        // Tasarım kuralları: çıkışta bilgi ekranı, sonra Map_8 (Map7_Level yönetir)
        if (Map7_Session.Design)
        {
            Map7_Level level = Map7_Level.Current;
            if (level == null || !level.Running) return;
            Map7_AudioManager.CelebrateExit(transform.position);
            level.ExitReached();
            return;
        }
        if (round == null) round = FindFirstObjectByType<Map7_Round>();
        if (round == null || round.IsOver()) return;

        Map7_AudioManager.CelebrateExit(transform.position);
        round.EndRound("Seviye tamamlandı!", true);
    }
}
