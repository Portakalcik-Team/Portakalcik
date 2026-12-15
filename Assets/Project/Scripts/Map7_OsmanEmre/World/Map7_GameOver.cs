using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Map 7 bitiş paneli (W07 + W09):
// - En iyi skoru PlayerPrefs ("Map7_best") ile saklar ve "Tekrar oyna" sunar.
// - W09 (Slayt 40–43): Time.timeScale = 0 iken bile Unscaled Time ile yumuşakça belirir (Alpha 0->1, Scale 0.8->1).
public class Map7_GameOver : MonoBehaviour
{
    // Panelin ortasındaki büyük sonuç yazısı
    [SerializeField] private TMP_Text resultText;

    // Diğer haritaların skoruyla karışmasın diye Map7 öneki
    private const string BestKey = "Map7_best";

    private CanvasGroup canvasGroup;
    private Animator panelAnimator;
    private float fallbackFade;
    private bool useFallbackFade;

    public void Configure(TMP_Text text)
    {
        resultText = text;
    }

    // Tur bitince Map7_Round bunu çağırır (won: çıkışa ulaşıldıysa true, süre bittiyse false)
    public void Show(string message, int score, bool won = false)
    {
        // En iyi skor bu bilgisayarda saklanır (Stop ve Unity kapanmasından sonra da kalır)
        int best = PlayerPrefs.GetInt(BestKey, 0);
        if (score > best) best = score;
        PlayerPrefs.SetInt(BestKey, best);

        if (resultText != null)
            resultText.text = message + "\nSkor " + score + "\nEn iyi " + best;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        panelAnimator = GetComponent<Animator>();
        if (panelAnimator != null && panelAnimator.runtimeAnimatorController != null)
        {
            // W09 (Slayt 42–43): oyun durduğunda (timeScale = 0) panel animasyonu gerçek zamanla oynasın
            panelAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            useFallbackFade = false;
        }
        else
        {
            // Henüz "Hafta 9 Kur" menüsü çalıştırılmadıysa bile Unscaled Time ile aynı fade-in etkisini uygula
            useFallbackFade = true;
            fallbackFade = 0f;
            canvasGroup.alpha = 0f;
            transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        }

        gameObject.SetActive(true);   // panel görünür olur (Animator klibi 0:00'dan başlar)

        // W10: Kazanma (level_complete 1+2) veya süre bitmesi (game_over 1+2) seslerini aynı anda çal
        Map7_AudioManager.PlayRoundEnd(won, gameObject);

        // First person'da fare kilitliydi: "Tekrar oyna" butonuna tıklanabilsin diye serbest bırak
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        if (!useFallbackFade) return;

        fallbackFade = Mathf.Clamp01(fallbackFade + Time.unscaledDeltaTime * 2f);
        if (canvasGroup != null) canvasGroup.alpha = fallbackFade;
        float s = Mathf.Lerp(0.8f, 1f, fallbackFade);
        transform.localScale = new Vector3(s, s, s);
        if (fallbackFade >= 1f) useFallbackFade = false;
    }

    // "Tekrar oyna" butonunun On Click () olayı bunu çağırır
    public void Restart()
    {
        // Round zamanı durdurmuştu (Time.timeScale = 0): sahneyi yüklemeden önce tekrar başlat
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
