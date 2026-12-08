using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// GameOverPanel objesine ekle. Panel başta kapalı durur (tikini kaldır), tur bitince açılır.
public class M10GameOver : MonoBehaviour
{
    [SerializeField] private TMP_Text resultText;

    void Awake()
    {
        EnsureBindings();
    }

    private void EnsureBindings()
    {
        if (resultText == null)
        {
            Transform rt = transform.Find("ResultText");
            if (rt != null) resultText = rt.GetComponent<TMP_Text>();
        }

        Transform btnTr = transform.Find("PlayAgainButton");
        if (btnTr != null)
        {
            Button btn = btnTr.GetComponent<Button>();
            if (btn == null) btn = btnTr.gameObject.AddComponent<Button>();
            btn.onClick.RemoveListener(Restart);
            btn.onClick.AddListener(Restart);
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Restart();
        }
    }

    // M10Round çağırır
    public void Show(string message, int score)
    {
        EnsureBindings();

        // Bu bilgisayarda saklanır. Anahtar "m10_best": diğer haritalarla karışmasın
        int best = PlayerPrefs.GetInt("m10_best", 0);
        if (score > best) best = score;
        PlayerPrefs.SetInt("m10_best", best);

        if (resultText != null)
        {
            resultText.alignment = TextAlignmentOptions.Center;
            resultText.text = $"{message}\n\nSkor: {score}\nEn İyi Skor: {best}";
        }
        gameObject.SetActive(true);
    }

    // Tekrar oyna butonu çağırır
    public void Restart()
    {
        Time.timeScale = 1f;      // M10Round zamanı durdurmuştu, önce başlat
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
