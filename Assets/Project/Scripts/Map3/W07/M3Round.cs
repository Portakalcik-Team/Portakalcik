using UnityEngine;
using TMPro;

// Map3 W07: turun skoru ve saati. HUD'u gunceller; sure siniri yok, saat ileri sayar.
public class M3Round : MonoBehaviour
{
    [SerializeField] private float roundLength = 90f;   // tur suresi (sn)
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private M3GameOver gameOver;
    [SerializeField] private Animator scoreAnim;   // W09: puan gelince skor yazisi ziplar

    private Color normalTimeColor;
    private int score;
    private float timeLeft;   // par suresinden kalan (0'a inince tur bitmez)
    private float elapsed;    // gecen sure: ekranda ileri sayar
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

        // sure siniri yok: saat ileri sayar, sure dolunca tur bitmez (cikisla ya da olumle biter)
        elapsed += Time.deltaTime;
        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
        ShowHud();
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

        timeText.color = normalTimeColor;
        int seconds = Mathf.FloorToInt(elapsed);
        int minutes = seconds / 60;
        timeText.text = minutes + ":" + (seconds % 60).ToString("00");
    }
}
