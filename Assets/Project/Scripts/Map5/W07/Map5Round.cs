using UnityEngine;
using TMPro;

// W07: Bir tur (round). Skoru ve kalan süreyi tutar, ikisini ekrana yazar.
// Süre bitince (ya da çıkış bulununca) turu bitirir ve Game Over panelini açar.
public class Map5Round : MonoBehaviour
{
    // turun uzunluğu ve ekrandaki iki yazı
    [SerializeField] private float roundLength = 90f;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    // tur bitince açılan ekran
    [SerializeField] private Map5GameOver gameOver;

    private int score;         // bu turdaki puan
    private float timeLeft;    // bitişe kalan saniye
    private bool over;         // tur bitince true olur

    public int Score { get { return score; } }   // seviye geçişi (Map5LevelFlow) okur

    void Start()
    {
        timeLeft = roundLength;   // saat dolu başlar
    }

    void Update()
    {
        if (over) return;     // bitti: artık hiçbir şey değişmez

        // geri say, ama sıfırın altına inme
        timeLeft -= Time.deltaTime;
        if (timeLeft < 0f) timeLeft = 0f;
        ShowHud();
        if (timeLeft <= 0f) EndRound("Süre bitti!");
    }

    // teslim alanı ve çıkış bunu çağırır
    public void AddPoints(int points)
    {
        if (over) return;
        score += points;
    }

    // süre bitti ya da başka bir script turu bitiriyor
    public void EndRound(string message)
    {
        if (over) return;
        over = true;
        ShowHud();             // son skoru da ekrana yaz
        Time.timeScale = 0f;   // dünyayı durdur
        gameOver.Show(message, score);
    }

    // iki sayıyı ekrana yaz
    void ShowHud()
    {
        scoreText.text = "Skor " + score;
        int seconds = Mathf.CeilToInt(timeLeft);
        int minutes = seconds / 60;
        timeText.text = minutes + ":" + (seconds % 60).ToString("00");
    }
}
