// W11: Zorluk eğrisinin bir satırı: ne zaman, kaç düşman, ne kadar hızlı.
// Bir nesneye takılmaz; Map5WaveSpawner'ın listesinde görünür.
[System.Serializable]
public class Map5Wave
{
    public float startTime = 10f;   // tur başladıktan kaç saniye sonra
    public int count = 1;           // bu dalgada kaç düşman var
    public float speed = 3f;        // ne kadar hızlı yürürler (m/s)
}
