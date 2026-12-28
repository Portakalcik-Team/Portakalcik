using UnityEngine;
using TMPro;

// Map3 W07: turun skoru ve saati. HUD'u gunceller, sure bitince turu kapatir.
public class M3Round : MonoBehaviour
{
    [SerializeField] private float roundLength = 90f;   // tur suresi (sn)
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private M3GameOver gameOver;
    [SerializeField] private Animator scoreAnim;   // W09: puan gelince skor yazisi ziplar

    private Color normalTimeColor;
    private int score;
    private float timeLeft;
    private bool over;
    private readonly int[] deliveries = new int[3];
    public float Elapsed => roundLength - timeLeft;

    void Start()
    {
        normalTimeColor = timeText.color;
        timeLeft = roundLength;
        ShowHud();
    }

    void Update()
    {
        if (over) return;

        // saat geri sayar
        timeLeft -= Time.deltaTime;
        if (timeLeft < 0f) timeLeft = 0f;
        ShowHud();

        if (timeLeft <= 0f) EndRound("Süre bitti!");
    }

    // teslim alani cagirir
    public void RecordDelivery(int points)
    {
        // Ağır kargo üç puandır ama tek teslimattır.
        int third = Mathf.Clamp(Mathf.FloorToInt(Elapsed * 3f / roundLength), 0, 2);
        deliveries[third]++;
        score += points;
        if (scoreAnim != null) scoreAnim.SetTrigger("Pop");
        ShowHud();
    }

    public int Score()
    {
        return score;
    }

    // seviye gecisi (M3LevelFlow): onceki haritalardan gelen puan
    public void AddPoints(int points)
    {
        score += points;
        ShowHud();
    }

    public void EndRound(string message)
    {
        if (over) return;      // tur bir kez biter
        over = true;
        Debug.Log($"Map3 | Turun üç bölümündeki teslimatlar: {deliveries[0]} / {deliveries[1]} / {deliveries[2]}", this);
        Time.timeScale = 0f;   // oyunu dondur
        gameOver.Show(message, score);
    }

    void ShowHud()
    {
        scoreText.text = "Skor " + score;

        timeText.color = timeLeft <= 10f ? new Color32(255, 65, 65, 255) : normalTimeColor;
        int seconds = Mathf.CeilToInt(timeLeft);
        int minutes = seconds / 60;
        timeText.text = minutes + ":" + (seconds % 60).ToString("00");
    }
}
