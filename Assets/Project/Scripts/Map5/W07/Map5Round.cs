using UnityEngine;
using TMPro;

// W07: Bir tur (round). Skoru ve geçen süreyi tutar, ikisini ekrana yazar.
// Süre sınırı yok, saat ileri sayar. Seviye geçişi kurulmadıysa çıkışta turu bitirip Game Over panelini açar.
public class Map5Round : MonoBehaviour
{
    // turun uzunluğu ve ekrandaki iki yazı
    [SerializeField] private float roundLength = 90f;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    // tur bitince açılan ekran
    [SerializeField] private Map5GameOver gameOver;

    private int score;         // bu turdaki puan
    private float timeLeft;    // par süresinden kalan (0'a inince tur bitmez)
    private float elapsed;     // geçen süre: ekranda ileri sayar
    private bool over;         // tur bitince true olur

    public int Score { get { return score; } }   // seviye geçişi (Map5LevelFlow) okur

    void Start()
    {
        timeLeft = roundLength;   // saat dolu başlar
    }

    void Update()
    {
        if (over) return;     // bitti: artık hiçbir şey değişmez

        // süre sınırı yok: saat ileri sayar, süre dolunca tur bitmez (çıkışla ya da ölümle biter)
        elapsed += Time.deltaTime;
        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
        ShowHud();
    }

    // teslim alanı ve çıkış bunu çağırır
    public void AddPoints(int points)
    {
        if (over) return;
        score += points;
    }

    // başka bir script turu bitiriyor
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
        int seconds = Mathf.FloorToInt(elapsed);
        int minutes = seconds / 60;
        timeText.text = minutes + ":" + (seconds % 60).ToString("00");
    }
}
