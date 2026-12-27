// Zorluk eğrisinin bir satırı (W11): ne zaman, kaç düşman, ne kadar hızlı.
// Bir nesneye eklenmez; Map7_LevelSetup üzerindeki "Waves" listesinde Inspector'dan düzenlenir.
[System.Serializable]
public class Map7_Wave
{
    public float startTime = 10f;   // turun kaçıncı saniyesinde gelir
    public int count = 1;           // bu dalgada kaç düşman
    public float speed = 3f;        // yürüme hızı (m/sn)

    public Map7_Wave() { }

    public Map7_Wave(float startTime, int count, float speed)
    {
        this.startTime = startTime;
        this.count = count;
        this.speed = speed;
    }
}
