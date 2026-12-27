using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// AI NOTU: Map4'ün kendi ekranı (ortak değil). Her harita kendi HUD'unu kurar; bunu örnek alıp kopyalayabilirsin.
/// <summary>
/// Map4'ün oyun ekranı:
///   sol üst: geçen süre + puan · sağ üst: yuvarlak mini harita (çıkış yönü kenarda)
///   sol alt: can · sağ alt: portakal sayısı
/// Değerleri M4Session ve M4Level'dan okur. Görünüşü M4_HUD prefab'ında düzenlenebilir.
/// </summary>
public class M4GameHUD : MonoBehaviour
{
    [SerializeField] private M4Level level;

    [Header("Yazılar")]
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text orangeText;
    [SerializeField] private TMP_Text messageText;

    [Header("Etkileşim ipucu (ör. ağaç hasadı)")]
    [SerializeField] private GameObject prompt;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private Image promptFill;

    [Header("Can çubuğu")]
    [SerializeField] private Image healthFill;
    [SerializeField] private Gradient healthColors;

    [Header("Mini harita")]
    [SerializeField] private RawImage minimapImage;
    [SerializeField] private RectTransform exitPivot;            // döndükçe çıkış oku dairenin kenarında gezer
    [SerializeField] private float minimapRange = 18f;           // merkezden kenara kaç metre görünür
    [SerializeField] private int minimapResolution = 512;
    [SerializeField] private Color minimapBackground = new Color(0.08f, 0.12f, 0.08f);

    [Header("Katmanlar")]
    [SerializeField] private CanvasGroup gameplayGroup;          // geçişlerde gizlenen oyun ekranı
    [SerializeField] private CanvasGroup fade;                   // tam ekran siyah

    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");
    private Camera minimapCamera;
    private RenderTexture minimapTexture;

    void Awake()
    {
        if (level == null) level = GetComponent<M4Level>();
        if (messageText != null) messageText.gameObject.SetActive(false);
        HidePrompt();
        SetFade(0f);
    }

    void Start()
    {
        CreateMinimapCamera();
    }

    void OnDestroy()
    {
        if (minimapTexture != null) minimapTexture.Release();
    }

    // Mini harita 50 m yukarıdan bakar: sisli haritada her şey sise gömülmesin diye bu kamera çizerken sis kapanır.
    private bool fogWas;

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeforeCamera;
        RenderPipelineManager.endCameraRendering += AfterCamera;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeforeCamera;
        RenderPipelineManager.endCameraRendering -= AfterCamera;
    }

    private void BeforeCamera(ScriptableRenderContext context, Camera cam)
    {
        if (cam != minimapCamera) return;
        fogWas = RenderSettings.fog;
        RenderSettings.fog = false;
    }

    private void AfterCamera(ScriptableRenderContext context, Camera cam)
    {
        if (cam == minimapCamera) RenderSettings.fog = fogWas;
    }

    void LateUpdate()
    {
        timeText.text = FormatTime(level != null ? level.Elapsed : 0f);
        scoreText.text = "Puan " + M4Session.Score.ToString("N0", Turkish);
        orangeText.text = M4Session.Oranges.ToString();

        float health01 = M4Session.Health / (float)M4Session.MaxHealth;
        healthText.text = M4Session.Health.ToString();
        healthFill.fillAmount = health01;
        healthFill.color = healthColors.Evaluate(health01);

        UpdateMinimap();
    }

    public void SetGameplayVisible(bool visible)
    {
        gameplayGroup.alpha = visible ? 1f : 0f;
    }

    public void SetFade(float alpha)
    {
        fade.alpha = alpha;
    }

    public IEnumerator Fade(float to, float duration)
    {
        float from = fade.alpha;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            fade.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        fade.alpha = to;
    }

    public void ShowMessage(string message)
    {
        messageText.text = message;
        messageText.gameObject.SetActive(true);
    }

    // progress01: basılı tutma ilerlemesi (0..1)
    public void ShowPrompt(string text, float progress01)
    {
        if (prompt == null) return;
        prompt.SetActive(true);
        promptText.text = text;
        promptFill.fillAmount = Mathf.Clamp01(progress01);
    }

    public void HidePrompt()
    {
        if (prompt != null) prompt.SetActive(false);
    }

    // ---------- Mini harita ----------

    // Oyuncunun tepesinde, aşağı bakan ortografik kamera; görüntüsü yuvarlak maskeli RawImage'a düşer.
    private void CreateMinimapCamera()
    {
        minimapTexture = new RenderTexture(minimapResolution, minimapResolution, 16);
        minimapTexture.name = "MinimapTexture";

        GameObject go = new GameObject("MinimapCamera");
        minimapCamera = go.AddComponent<Camera>();
        minimapCamera.orthographic = true;
        minimapCamera.orthographicSize = minimapRange;
        minimapCamera.clearFlags = CameraClearFlags.SolidColor;
        minimapCamera.backgroundColor = minimapBackground;
        minimapCamera.cullingMask = ~LayerMask.GetMask("UI");
        minimapCamera.nearClipPlane = 0.3f;
        minimapCamera.farClipPlane = 200f;
        minimapCamera.depth = -10f;
        minimapCamera.targetTexture = minimapTexture;
        minimapImage.texture = minimapTexture;

        if (level != null && level.Player != null) PlaceMinimapCamera(level.Player.transform);
    }

    private void UpdateMinimap()
    {
        if (minimapCamera == null || level == null || level.Player == null || !level.Player.activeInHierarchy) return;
        Transform player = level.Player.transform;
        PlaceMinimapCamera(player);

        // çıkış oku: oyuncunun baktığı yöne göre çıkışın açısı (saat yönünde, yukarı = ileri)
        if (level.Exit != null && exitPivot != null)
        {
            Vector3 toExit = level.Exit.position - player.position;
            toExit.y = 0f;
            Vector3 forward = player.forward;
            forward.y = 0f;
            float angle = Vector3.SignedAngle(forward, toExit, Vector3.up);
            exitPivot.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }

    // Harita oyuncuyla birlikte döner: ekranın üstü her zaman oyuncunun baktığı yöndür.
    private void PlaceMinimapCamera(Transform player)
    {
        minimapCamera.transform.SetPositionAndRotation(
            player.position + Vector3.up * 50f,
            Quaternion.Euler(90f, player.eulerAngles.y, 0f));
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }
}
