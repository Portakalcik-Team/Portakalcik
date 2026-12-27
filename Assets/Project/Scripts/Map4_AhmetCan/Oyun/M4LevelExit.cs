using UnityEngine;

// AI NOTU: Map4'e özel (ortak değil). Map4'te çıkış artık kum girdabıdır (M4VortexPull); bu eski kutu çıkışı içindir.
/// <summary>
/// Haritanın çıkışına eklenir. Oyuncu değince M4Level'a haber verir,
/// o da (Seviye 10 hariç) düşme geçişini başlatır.
/// </summary>
public class M4LevelExit : MonoBehaviour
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
        M4Level level = M4Level.Current;
        if (level != null && level.IsPlayer(other)) level.ExitReached();
    }
}
