using UnityEngine;
using TMPro;

// Hafta 7: Raunt süresini, puanı ve HUD metinlerini yönetir; süre sınırı yok, saat ileri sayar
public class Map6Round : MonoBehaviour
{
    [Header("Raunt Süresi Özelliği")]
    [SerializeField] private float roundLength = 90f;

    [Header("HUD Metin Özelliği")]
    [SerializeField] private TMP_Text scoreText = null;
    [SerializeField] private TMP_Text timeText = null;

    [Header("Bitiş Ekranı Özelliği")]
    [SerializeField] private Map6GameOver gameOver = null;

    private int score;
    private float timeLeft;   // par süresinden kalan (0'a inince tur bitmez)
    private float elapsed;    // geçen süre: ekranda ileri sayar
    private bool over;

    public int Score => score;   // seviye geçişi (Map6LevelFlow) okur

    void Start()
    {
        timeLeft = roundLength;
        ShowHud();
    }

    void Update()
    {
        if (over) return;

        // süre sınırı yok: saat ileri sayar, süre dolunca tur bitmez (çıkışla ya da ölümle biter)
        elapsed += Time.deltaTime;
        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);

        ShowHud();
    }

    public void AddPoints(int points)
    {
        if (over) return;

        score += points;
        ShowHud();
    }

    void EndRound(string message)
    {
        over = true;
        Time.timeScale = 0f;
        if (gameOver != null)
        {
            gameOver.Show(message, score);
        }
    }

    void ShowHud()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score " + score;
        }

        if (timeText != null)
        {
            int secs = Mathf.FloorToInt(elapsed);
            timeText.text = (secs / 60) + ":" + (secs % 60).ToString("00");
        }
    }
}
