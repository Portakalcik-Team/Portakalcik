using UnityEngine;
using TMPro;

// BOŞ bir objeye ekle ("M10Round" adında). Tur süresi, skor, ekrandaki yazılar, bitiş.
// Skoru artıran herkes M10Round.Instance.AddPoints(n) çağırır. Bitirmek için EndRound("mesaj").
public class M10Round : MonoBehaviour
{
    public static M10Round Instance;

    [SerializeField] private float roundLength = 90f;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private M10GameOver gameOver;

    private int score;
    private float timeLeft;
    private bool over;

    public static bool Stopped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Stopped = false;
        Instance = null;
    }
    public bool Over { get { return over; } }
    public float TimeLeft { get { return timeLeft; } }
    public int Score { get { return score; } }

    void Awake()
    {
        Instance = this;
        Stopped = false;
        Time.timeScale = 1f;          // önceki tur zamanı durdurduysa tekrar başlat
    }

    void Start()
    {
        timeLeft = roundLength;
        ResolveGameOver();
        ShowHud();
    }

    private M10GameOver ResolveGameOver()
    {
        if (gameOver != null) return gameOver;

        M10GameOver[] found = FindObjectsByType<M10GameOver>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (found != null && found.Length > 0)
        {
            gameOver = found[0];
            return gameOver;
        }

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform panel = canvas.transform.Find("GameOverPanel");
            if (panel != null)
            {
                gameOver = panel.GetComponent<M10GameOver>();
                if (gameOver == null) gameOver = panel.gameObject.AddComponent<M10GameOver>();
                return gameOver;
            }
        }
        return null;
    }

    void Update()
    {
        if (over) return;
        timeLeft -= Time.deltaTime;
        if (timeLeft < 0f) timeLeft = 0f;
        ShowHud();
        if (timeLeft <= 0f) EndRound("GAME OVER!\nSüre Doldu!");
    }

    public void AddPoints(int points)
    {
        if (over) return;
        score += points;
    }

    public void StopForVictory()
    {
        over = true;
        Stopped = true;
        if (scoreText != null) scoreText.gameObject.SetActive(false);
        if (timeText != null) timeText.gameObject.SetActive(false);
    }

    // Süre bitince, ölünce ya da çıkışa girince çağrılır
    public void EndRound(string message)
    {
        if (over) return;
        over = true;
        Stopped = true;
        Time.timeScale = 0f;                // dünya durur
        Cursor.lockState = CursorLockMode.None;   // buton tıklanabilsin
        Cursor.visible = true;

        M10GameOver go = ResolveGameOver();
        if (go != null) go.Show(message, score);
    }

    void ShowHud()
    {
        if (scoreText != null) scoreText.text = "Skor " + score;
        int seconds = Mathf.CeilToInt(timeLeft);
        int minutes = seconds / 60;
        if (timeText != null) timeText.text = minutes + ":" + (seconds % 60).ToString("00");
    }
}
