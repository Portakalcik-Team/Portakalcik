using UnityEngine;
using UnityEngine.UI;
using TMPro;

// BOŞ bir objeye ekle ("M10Round" adında). Tur süresi, skor, ekrandaki yazılar, bitiş.
// Skoru artıran herkes M10Round.Instance.AddPoints(n) çağırır. Bitirmek için EndRound("mesaj").
public class M10Round : MonoBehaviour
{
    public static M10Round Instance;

    [SerializeField] private float roundLength = 120f;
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

    private TMP_Text timeTextRef;
    private Image timeBgImage;
    private Image scoreBgImage;

    void Start()
    {
        timeLeft = roundLength;
        ResolveGameOver();
        ApplyVolcanicHudTheme();
        ShowHud();
    }

    private void ApplyVolcanicHudTheme()
    {
        if (scoreText != null)
        {
            scoreText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            scoreText.fontSize = 26f;
            scoreText.characterSpacing = 3.5f;
            scoreText.alignment = TextAlignmentOptions.Center;
            scoreText.color = Color.white;
            scoreText.enableVertexGradient = true;
            scoreText.colorGradient = new VertexGradient(
                new Color(1f, 0.92f, 0.62f),
                new Color(1f, 0.92f, 0.62f),
                new Color(0.95f, 0.34f, 0.16f),
                new Color(0.95f, 0.34f, 0.16f)
            );
            scoreText.outlineWidth = 0.26f;
            scoreText.outlineColor = new Color32(14, 4, 6, 255);

            Sprite scoreSp = M10HudStyle.GetChamferedSprite(
                "ui_score_card", 240, 56, 14,
                new Color(0.14f, 0.03f, 0.05f, 0.90f),
                new Color(0.05f, 0.02f, 0.03f, 0.95f),
                new Color(0.82f, 0.18f, 0.14f, 0.96f),
                new Color(1f, 0.45f, 0.12f, 1f),
                true, true
            );
            scoreBgImage = EnsureBadgeBehind(scoreText, "M10_ScoreBadge", scoreSp, new Vector2(246f, 56f));
        }

        if (timeText != null)
        {
            timeTextRef = timeText;
            timeText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            timeText.fontSize = 30f;
            timeText.characterSpacing = 4f;
            timeText.alignment = TextAlignmentOptions.Center;
            timeText.color = Color.white;
            timeText.enableVertexGradient = true;
            timeText.colorGradient = new VertexGradient(
                new Color(1f, 0.96f, 0.90f),
                new Color(1f, 0.96f, 0.90f),
                new Color(0.90f, 0.26f, 0.22f),
                new Color(0.90f, 0.26f, 0.22f)
            );
            timeText.outlineWidth = 0.28f;
            timeText.outlineColor = new Color32(14, 4, 6, 255);

            Sprite timeSp = M10HudStyle.GetChamferedSprite(
                "ui_time_card", 220, 58, 16,
                new Color(0.16f, 0.03f, 0.05f, 0.92f),
                new Color(0.05f, 0.02f, 0.03f, 0.96f),
                new Color(0.92f, 0.16f, 0.16f, 0.98f),
                new Color(1f, 0.22f, 0.14f, 1f),
                false, true
            );
            timeBgImage = EnsureBadgeBehind(timeText, "M10_TimeBadge", timeSp, new Vector2(220f, 58f));
        }
    }

    private Image EnsureBadgeBehind(TMP_Text targetText, string badgeName, Sprite slicedSprite, Vector2 targetSize)
    {
        if (targetText == null || targetText.transform.parent == null) return null;

        RectTransform textRt = targetText.rectTransform;
        Transform parent = targetText.transform.parent;
        Transform existing = parent.Find(badgeName);
        GameObject bgObj = existing != null ? existing.gameObject : new GameObject(badgeName);
        if (existing == null) bgObj.transform.SetParent(parent, false);

        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        if (bgRt == null) bgRt = bgObj.AddComponent<RectTransform>();
        bgRt.anchorMin = textRt.anchorMin;
        bgRt.anchorMax = textRt.anchorMax;
        bgRt.pivot = textRt.pivot;
        bgRt.anchoredPosition = textRt.anchoredPosition;
        bgRt.sizeDelta = targetSize;
        textRt.sizeDelta = targetSize;

        int textIdx = targetText.transform.GetSiblingIndex();
        if (bgObj.transform.GetSiblingIndex() > textIdx)
        {
            bgObj.transform.SetSiblingIndex(textIdx);
        }

        Outline oldOutline = bgObj.GetComponent<Outline>();
        if (oldOutline != null) Destroy(oldOutline);

        Image img = bgObj.GetComponent<Image>();
        if (img == null) img = bgObj.AddComponent<Image>();
        img.sprite = slicedSprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        img.raycastTarget = false;

        return img;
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
        if (scoreBgImage != null) scoreBgImage.gameObject.SetActive(false);
        if (timeBgImage != null) timeBgImage.gameObject.SetActive(false);
    }

    // Süre bitince, ölünce ya da çıkışa girince çağrılır
    public void EndRound(string message)
    {
        if (over) return;
        over = true;
        Stopped = true;
        if (M10AudioManager.Instance != null) M10AudioManager.Instance.CloseSettingsPanel();
        Time.timeScale = 0f;                // dünya durur
        Cursor.lockState = CursorLockMode.None;   // buton tıklanabilsin
        Cursor.visible = true;

        M10GameOver go = ResolveGameOver();
        if (go != null) go.Show(message, score);
    }

    void ShowHud()
    {
        if (scoreText != null) scoreText.text = "SKOR  " + score;
        int seconds = Mathf.CeilToInt(timeLeft);
        int minutes = seconds / 60;
        if (timeText != null)
        {
            timeText.text = minutes + ":" + (seconds % 60).ToString("00");
            if (timeLeft <= 15f && !over)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);
                timeText.color = Color.Lerp(new Color(1f, 0.16f, 0.16f), new Color(1f, 0.78f, 0.28f), pulse);
                timeText.transform.localScale = Vector3.one * (1f + pulse * 0.08f);
                if (timeBgImage != null)
                {
                    timeBgImage.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.45f), pulse);
                }
            }
            else
            {
                timeText.color = Color.white;
                timeText.transform.localScale = Vector3.one;
                if (timeBgImage != null) timeBgImage.color = Color.white;
            }
        }
    }
}
