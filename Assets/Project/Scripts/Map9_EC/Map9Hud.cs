using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Seviye 9: oyun ekranı — sol alt can çubuğu · sağ alt portakal · ortada nişangâh, ağaç ipucu, mesaj
// Süre ve puanı Map9Round yazar; burası canı ve cepheneyi her karede gösterir
public class Map9Hud : MonoBehaviour
{
    public static Map9Hud Current { get; private set; }

    [Header("Can çubuğu (sol alt)")]
    [SerializeField] private RectTransform healthFill;   // genişliği canla küçülür
    [SerializeField] private Image healthFillImage;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Gradient healthColors;
    [SerializeField] private Image hurtOverlay;          // vurulunca ekran kenarı kızarır

    [Header("Portakal (sağ alt)")]
    [SerializeField] private TMP_Text orangeText;

    [Header("Ağaç ipucu (ortada, altta)")]
    [SerializeField] private GameObject prompt;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private RectTransform promptFill;

    [Header("Mesaj (ortada)")]
    [SerializeField] private TMP_Text messageText;

    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");
    private float orangeFlash;   // portakal bitti: sayı kırmızı yanıp söner
    private float hurt;
    private int lastHealth = -1;
    private int promptFrame = -10;

    void Awake()
    {
        Current = this;
        if (messageText != null) messageText.gameObject.SetActive(false);
        if (prompt != null) prompt.SetActive(false);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    void LateUpdate()
    {
        // can: çubuk, renk, sayı
        int health = Map9Session.Health;
        float h01 = health / (float)Map9Session.MaxHealth;
        healthFill.anchorMax = new Vector2(h01, 1f);
        healthFillImage.color = healthColors.Evaluate(h01);
        healthText.text = health.ToString();
        if (lastHealth >= 0 && health < lastHealth) hurt = 1f;
        lastHealth = health;
        hurt = Mathf.MoveTowards(hurt, 0f, Time.unscaledDeltaTime * 2.5f);
        if (hurtOverlay != null) hurtOverlay.color = new Color(0.8f, 0f, 0f, 0.35f * hurt);

        // portakal
        orangeFlash = Mathf.MoveTowards(orangeFlash, 0f, Time.unscaledDeltaTime * 2f);
        orangeText.text = Map9Session.Oranges.ToString("N0", Turkish);
        orangeText.color = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), orangeFlash);

        // ipucu: bu karede kimse göstermediyse kapanır (ağaçtan uzaklaşınca)
        if (prompt != null && prompt.activeSelf && Time.frameCount > promptFrame + 1) prompt.SetActive(false);
    }

    // ağaç her kare çağırır; progress01 = basılı tutma ilerlemesi
    public void ShowPrompt(string text, float progress01)
    {
        if (prompt == null) return;
        prompt.SetActive(true);
        promptText.text = text;
        promptFill.anchorMax = new Vector2(Mathf.Clamp01(progress01), promptFill.anchorMax.y);
        promptFrame = Time.frameCount;
    }

    public void FlashOranges()
    {
        orangeFlash = 1f;
    }

    public void ShowMessage(string text)
    {
        messageText.text = text;
        messageText.gameObject.SetActive(true);
    }
}
