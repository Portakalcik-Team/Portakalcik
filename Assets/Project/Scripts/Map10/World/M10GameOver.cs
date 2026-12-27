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

        ApplyGameOverTheme();
    }

    private void ApplyGameOverTheme()
    {
        Image panelImg = GetComponent<Image>();
        if (panelImg != null)
        {
            panelImg.color = new Color(0.06f, 0.01f, 0.02f, 0.93f);
        }

        // Ortada kesik köşeli kanlı korku kartı
        Transform cardTr = transform.Find("M10_GameOverCard");
        GameObject cardObj = cardTr != null ? cardTr.gameObject : new GameObject("M10_GameOverCard");
        if (cardTr == null)
        {
            cardObj.transform.SetParent(transform, false);
            cardObj.transform.SetAsFirstSibling();
        }
        RectTransform cardRt = cardObj.GetComponent<RectTransform>();
        if (cardRt == null) cardRt = cardObj.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.anchoredPosition = new Vector2(0f, -35f);
        cardRt.sizeDelta = new Vector2(720f, 480f);

        Image cardImg = cardObj.GetComponent<Image>();
        if (cardImg == null) cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = M10HudStyle.GetChamferedSprite(
            "ui_gameover_card", 320, 220, 24,
            new Color(0.14f, 0.02f, 0.04f, 0.96f),
            new Color(0.04f, 0.01f, 0.02f, 0.98f),
            new Color(0.88f, 0.14f, 0.14f, 1f),
            new Color(1f, 0.28f, 0.12f, 1f),
            false, true
        );
        cardImg.type = Image.Type.Sliced;
        cardImg.raycastTarget = false;

        if (resultText != null && resultText.gameObject.activeInHierarchy)
        {
            resultText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            resultText.fontSize = 42f;
            resultText.characterSpacing = 2.5f;
            resultText.color = Color.white;
            resultText.enableVertexGradient = true;
            resultText.colorGradient = new VertexGradient(
                new Color(1f, 0.88f, 0.48f),
                new Color(1f, 0.88f, 0.48f),
                new Color(0.95f, 0.22f, 0.16f),
                new Color(0.95f, 0.22f, 0.16f)
            );
            if (resultText.canvasRenderer != null)
            {
                resultText.outlineWidth = 0.28f;
                resultText.outlineColor = new Color32(15, 3, 4, 255);
            }
        }

        Transform btnTr = transform.Find("PlayAgainButton");
        if (btnTr != null)
        {
            Outline oldOut = btnTr.GetComponent<Outline>();
            if (oldOut != null) Destroy(oldOut);

            Image btnImg = btnTr.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.sprite = M10HudStyle.GetChamferedSprite(
                    "ui_gameover_btn", 240, 72, 16,
                    new Color(0.68f, 0.10f, 0.10f, 1f),
                    new Color(0.32f, 0.04f, 0.05f, 1f),
                    new Color(1f, 0.56f, 0.18f, 1f),
                    new Color(1f, 0.26f, 0.14f, 1f),
                    false, true
                );
                btnImg.type = Image.Type.Sliced;
                btnImg.color = Color.white;
            }

            TMP_Text btnText = btnTr.GetComponentInChildren<TMP_Text>(true);
            if (btnText != null)
            {
                btnText.text = "YENİDEN BAŞLA [R]";
                btnText.fontStyle = FontStyles.Bold;
                btnText.fontSize = 25f;
                btnText.characterSpacing = 2.5f;
                btnText.color = new Color(1f, 0.96f, 0.9f);
            }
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
        // Panel aktif olduktan sonra TMP_Text bileşenlerinin CanvasRenderer'ı hazır olur
        gameObject.SetActive(true);
        EnsureBindings();
        transform.SetAsLastSibling();

        // Bu bilgisayarda saklanır. Anahtar "m10_best": diğer haritalarla karışmasın
        int best = PlayerPrefs.GetInt("m10_best", 0);
        if (score > best) best = score;
        PlayerPrefs.SetInt("m10_best", best);

        if (resultText != null)
        {
            resultText.alignment = TextAlignmentOptions.Center;
            resultText.text = $"{message}\n\nSKOR: {score}\nEN İYİ SKOR: {best}";
        }
    }

    // Tekrar oyna butonu çağırır
    public void Restart()
    {
        Time.timeScale = 1f;      // M10Round zamanı durdurmuştu, önce başlat
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
