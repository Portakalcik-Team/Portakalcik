using UnityEngine;
using TMPro;

public class Map0Round : MonoBehaviour
{
    [SerializeField] private float roundLength = 90f; // tur süresi (saniye)
    [SerializeField] private TMP_Text scoreText; // ekrandaki skor yazısı
    [SerializeField] private TMP_Text timeText; // ekrandaki süre yazısı
    [SerializeField] private Map0GameOver gameOver; // tur bitince açılacak ekran

    private int score; // şimdiye kadarki puan
    private float timeLeft; // par süresinden kalan (0'a inince tur bitmez)
    private float elapsed; // geçen süre: ekranda ileri sayar
    private bool over; // tur bitti mi

    // Turu başlat: süreyi kur ve HUD'u göster
    void Start()
    {
        timeLeft = roundLength;
        ShowHud();
    }

    // Her karede süreyi azalt ve HUD'u güncelle
    void Update()
    {
        if (over) return;

        // süre sınırı yok: saat ileri sayar, süre dolunca tur bitmez (çıkışla biter)
        elapsed += Time.deltaTime;
        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
        ShowHud();
    }

    // Puan ekle (tur bittiyse yok say)
    public void AddPoints(int points)
    {
        if (over) return;
        score += points;
    }

    // Turu bitir: oyunu durdur ve sonuç ekranını aç
    public void EndRound(string message)
    {
        if (over) return;
        over = true;
        Time.timeScale = 0f;
        gameOver.Show(message, score);
    }

    // Skor ve süre yazılarını güncelle
    void ShowHud()
    {
        scoreText.text = "Skor " + score;
        int seconds = Mathf.FloorToInt(elapsed);
        int minutes = seconds / 60;
        timeText.text = minutes + ":" + (seconds % 60).ToString("00");
    }
}
