using UnityEngine;

/// <summary>
/// Haritanın çıkışına eklenir. Oyuncu değince PortakalcikLevel'a haber verir,
/// o da (Seviye 10 hariç) düşme geçişini başlatır.
/// </summary>
public class LevelExitTrigger : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        Check(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        Check(collision.collider);
    }

    private void Check(Collider other)
    {
        PortakalcikLevel level = PortakalcikLevel.Current;
        if (level != null && level.IsPlayer(other)) level.ExitReached();
    }
}
