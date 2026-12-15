using UnityEngine;
using TMPro;

// Seviye 9: bir tur — skor, geri sayım ve bitiş (Hafta 7) · 5 puanda seviye tamam (Hafta 10)
public class Map9Round : MonoBehaviour
{
    // tur süresi, hedef skor ve iki HUD yazısı
    [SerializeField] private float roundLength = 90f;
    [SerializeField] private int targetScore = 5;      // denge dokümanı
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    // bitiş ekranı
    [SerializeField] private Map9GameOver gameOver;
    // yeni: hedefe ulaşınca tebrik + havai fişek ekranı (Hafta 10)
    [SerializeField] private Map9LevelComplete levelComplete;

    private int score;        // bu turdaki puan
    private float timeLeft;   // bitişe kalan saniye
    private bool over;        // tur bitince true

    void Start()
    {
        timeLeft = roundLength;   // saat dolu başlar
    }

    void Update()
    {
        if (over) return;   // bitti: artık hiçbir şey değişmez

        // geri say, ama sıfırın altına inme
        timeLeft -= Time.deltaTime;
        if (timeLeft < 0f) timeLeft = 0f;
        ShowHud();

        // süre bitti: hedefe ulaşan zaten kazandı (AddPoints) — buraya gelen yetişemedi
        if (timeLeft <= 0f) EndRound("Süre doldu!");
    }

    // çıkış bunu çağırır
    public void AddPoints(int points)
    {
        if (over) return;
        score += points;
        ShowHud();   // yeni: son puan da köşede görünsün

        // yeni: hedefe ulaştı → seviye tamam (Hafta 10)
        if (score >= targetScore) Win();
    }

    // 5 puan teslim edildi: dünya durur, tebrik ekranı gelir
    void Win()
    {
        over = true;
        Time.timeScale = 0f;
        levelComplete.Show(score);
    }

    // süre bitti — ya da başka bir script turu bitiriyor
    public void EndRound(string message)
    {
        if (over) return;
        over = true;
        Time.timeScale = 0f;   // dünyayı durdur
        gameOver.Show(message, score);
    }

    // iki sayıyı ekrana yaz
    void ShowHud()
    {
        scoreText.text = "Skor " + score + "/" + targetScore;
        int seconds = Mathf.CeilToInt(timeLeft);
        int minutes = seconds / 60;
        timeText.text = minutes + ":" + (seconds % 60).ToString("00");
        // yeni: son 10 saniye kırmızı — gözü saate çeker (Hafta 10, ek)
        timeText.color = timeLeft <= 10f ? new Color32(0xFF, 0x4D, 0x4D, 255) : Color.white;
    }
}
