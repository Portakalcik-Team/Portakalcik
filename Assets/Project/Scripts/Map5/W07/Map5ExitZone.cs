using UnityEngine;

// W07: Labirentin çıkışı. Oyuncu çıkışa ulaşınca bonus puan alır ve tur biter.
public class Map5ExitZone : MonoBehaviour
{
    [SerializeField] private Map5Round round;      // turu yöneten nesne
    [SerializeField] private int bonusPoints = 5;  // çıkışı bulmanın ödülü

    void OnTriggerEnter(Collider other)
    {
        // Kim? Sadece oyuncu
        if (!other.CompareTag("Player")) return;

        // Yap: bonusu ver, turu bitir
        round.AddPoints(bonusPoints);
        if (Map5LevelFlow.Current != null) { Map5LevelFlow.ExitReached(); return; }   // düşüşle sonraki haritaya
        round.EndRound("Çıkışı buldun!");
    }
}
