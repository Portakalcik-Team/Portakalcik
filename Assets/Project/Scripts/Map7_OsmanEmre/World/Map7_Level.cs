using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Map 7'nin tasarım dökümanı kurallarıyla seviye akışı (Portakalcik_Oyun_Tasarimi.md):
//  - 100 can, canavar saldırısı, ölünce bir alt seviyenin (Map_6) başından devam (portakal/puan giriş değerlerine döner, −7×50 puan)
//  - tur sayacı yok; "par süresi" (660 sn) sadece süre bonusu için: (par − geçen) × 3
//  - çıkışta bilgi ekranı (canavar/ağaç sayıları, seviye puanı, aktarılan portakal), onaylayınca Map_8
//  - ekran: can çubuğu, portakal, puan, süre, mini harita (M)
// Map7_LevelSetup oyun başlayınca bunu kurar. Eski haftalık ödev kuralları Map7_Session.Design = false ile geri açılır.
public class Map7_Level : MonoBehaviour
{
    public static Map7_Level Current { get; private set; }

    // Canavarlar, ağaçlar vb. "oyun akıyor mu?" diye sorar (Level yoksa eski mod: akıyor sayılır)
    public static bool IsRunning { get { return Current == null || Current.running; } }

    public bool Running { get { return running; } }

    private int levelNumber = 7;
    private float parSeconds = 660f;
    private int orangesTotal;
    private int treesTotal;
    private int monstersTotal;
    private string nextSceneOverride = "";

    private GameObject player;
    private bool running = true;
    private float elapsed;
    private int monstersKilled;
    private int monsterPoints;
    private int treesEmptied;
    private int orangesHarvested;

    // UI
    private Canvas canvas;
    private TMP_Text scoreText, timeText, orangeText, healthText, messageText;
    private RectTransform healthFill;
    private Image flash, fade;
    private GameObject infoPanel;
    private TMP_Text infoText;
    private float messageTimer;
    private float flashAlpha;
    private bool infoShown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Current = null;
    }

    // Map7_LevelSetup çağırır
    public static Map7_Level Begin(GameObject player, int level, float parSeconds, int orangesTotal,
        int treesTotal, int monstersTotal, Map7_MapInfo info, Vector3 exitWorld)
    {
        GameObject go = new GameObject("Map7_Level");
        Map7_Level lv = go.AddComponent<Map7_Level>();
        lv.Init(player, level, parSeconds, orangesTotal, treesTotal, monstersTotal, info, exitWorld);
        return lv;
    }

    void Init(GameObject playerGo, int level, float par, int oranges, int trees, int monsters, Map7_MapInfo info, Vector3 exitWorld)
    {
        Current = this;
        player = playerGo;
        levelNumber = level;
        parSeconds = par;
        orangesTotal = oranges;
        treesTotal = trees;
        monstersTotal = monsters;

        Map7_Session.RestoreHealth();   // seviyeye tam canla başla (Map4 ile aynı)
        HideLegacyHud();
        BuildUi();
        // ESC menüsü (Map7_PauseMenu): yalnızca oyun akarken, bilgi ekranı kapalıyken açılır
        Map7_PauseMenu.Create(() => running && !infoShown, RestartLevel, () => player).transform.SetParent(transform, false);
        if (player != null && info != null)
            Map7_MiniMap.Create(canvas.transform, info, player.transform, exitWorld);

        // Önceki harita düşüşle bittiyse oyuncu gökten düşerek gelir (Map7_FallFx)
        if (Map7_Session.ArrivingByFall)
        {
            Map7_Session.ArrivingByFall = false;
            StartCoroutine(ArriveByFall());
        }
        ShowMessage("Seviye " + levelNumber + " — Zigzag Kabusu\n<size=55%>E basılı tut: portakal topla · Sol tık: ateş · Shift: koş · M: harita</size>", 5f);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // Eski W07/W11 HUD yazıları (Skor / Süre / Dalga) tasarım kurallarında kullanılmaz
    void HideLegacyHud()
    {
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == "ScoreText" || t.name == "TimeText" || t.name == "WaveText") t.gameObject.SetActive(false);
    }

    // ---------- Akış ----------

    void Update()
    {
        if (running) elapsed += Time.deltaTime;

        RefreshHud();

        if (flashAlpha > 0f)
        {
            flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 2.2f);
            flash.color = new Color(0.8f, 0f, 0f, flashAlpha);
        }
        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f) messageText.text = "";
        }

        if (infoShown && Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            Continue();
    }

    void RefreshHud()
    {
        scoreText.text = "Puan " + Map7_Session.Score;
        orangeText.text = "Portakal  " + Map7_Session.Oranges;
        healthText.text = "Can " + Map7_Session.Health;
        healthFill.anchorMax = new Vector2(Map7_Session.Health / (float)Map7_Session.MaxHealth, 1f);

        int e = Mathf.FloorToInt(elapsed);
        int p = Mathf.RoundToInt(parSeconds);
        bool late = elapsed > parSeconds;
        timeText.text = Clock(e) + "  <size=60%>par " + Clock(p) + "</size>";
        timeText.color = late ? new Color(1f, 0.45f, 0.4f) : Color.white;
    }

    static string Clock(int seconds)
    {
        return (seconds / 60) + ":" + (seconds % 60).ToString("00");
    }

    public void MonsterKilled(int points)
    {
        monstersKilled++;
        monsterPoints += points;
    }

    public void OrangeHarvested(bool treeNowEmpty)
    {
        orangesHarvested++;
        if (treeNowEmpty) treesEmptied++;
    }

    public void ShowMessage(string text, float seconds)
    {
        messageText.text = text;
        messageTimer = seconds;
    }

    // ---------- Hasar ve ölüm ----------

    // Map7_Monster vurunca çağırır
    public void OnPlayerHit(int damage)
    {
        if (!running) return;
        Map7_Session.Damage(damage);
        flashAlpha = 0.5f;
        Map7_CameraShake.Shake(0.5f);
        Map7_AudioManager.PlayHit();
        if (player != null)
        {
            Map7_PlayerAnimator pa = player.GetComponentInParent<Map7_PlayerAnimator>();
            if (pa != null) pa.Hit();
        }
        if (Map7_Session.Health <= 0) PlayerDied();
    }

    public void PlayerDied()
    {
        if (!running) return;
        running = false;
        StartCoroutine(Die());
    }

    IEnumerator Die()
    {
        if (player != null) player.SetActive(false);   // ölü oyuncu yürümesin, canavarlar vurmayı bıraksın
        int target = levelNumber <= 1 ? levelNumber : levelNumber - 1;
        string line = target == levelNumber
            ? "Seviye " + target + " baştan başlıyor"
            : "Seviye " + target + " başına dönüyorsun";
        ShowMessage("Öldün!\n<size=55%>" + line + "   −" + (levelNumber * 50) + " puan</size>", 5f);
        Map7_AudioManager.PlayRoundEnd(false, gameObject);
        yield return new WaitForSecondsRealtime(2.2f);
        yield return Fade(1f, 0.6f);

        Map7_Session.ApplyDeath(levelNumber);
        string scene = target == levelNumber ? SceneManager.GetActiveScene().name : "Map_" + target;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("[Map7] '" + scene + "' Build Settings'te yok; aynı seviye yeniden başlıyor.");
            scene = SceneManager.GetActiveScene().name;
        }
        SceneManager.LoadScene(scene);
    }

    // ---------- Çıkış ve bilgi ekranı ----------

    public void ExitReached()
    {
        if (!running) return;
        running = false;

        int completion = 500 + levelNumber * 100;                                   // Seviye tamamlama
        int timeBonus = Mathf.Max(0, Mathf.RoundToInt((parSeconds - elapsed) * 3f)); // her erken saniye = 3 puan
        Map7_Session.AddScore(completion + timeBonus);
        int levelPoints = completion + timeBonus + monsterPoints;

        string text =
            "<size=80%>SEVİYE " + levelNumber + " TAMAMLANDI</size>\n\n" +
            "Canavar   " + monstersKilled + " / " + monstersTotal + "      Ağaç   " + treesEmptied + " / " + treesTotal +
            "      Toplanan portakal   " + orangesHarvested + " / " + orangesTotal + "\n\n" +
            "Seviye tamamlama   +" + completion + "\n" +
            "Süre bonusu   +" + timeBonus + "   <size=70%>(" + Clock(Mathf.FloorToInt(elapsed)) + " / par " + Clock(Mathf.RoundToInt(parSeconds)) + ")</size>\n" +
            "Canavar puanı   +" + monsterPoints + "\n" +
            "<b>Seviye puanı   " + levelPoints + "</b>\n\n" +
            "Toplam puan   " + Map7_Session.Score + "\n" +
            "Sonraki seviyeye aktarılan portakal   " + Map7_Session.Oranges;
        infoText.text = text;
        infoPanel.SetActive(true);
        infoShown = true;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Map7_AudioManager.PlayRoundEnd(true, infoPanel);
    }

    void Continue()
    {
        Time.timeScale = 1f;
        string next = string.IsNullOrEmpty(nextSceneOverride) ? "Map_" + (levelNumber + 1) : nextSceneOverride;
        if (!Application.CanStreamedLevelBeLoaded(next))
        {
            Debug.LogError("[Map7] '" + next + "' Build Settings'te yok.");
            Time.timeScale = 0f;
            infoText.text += "\n\n<color=#ff8080>" + next + " yüklenemedi (Build Settings)</color>";
            return;
        }
        infoShown = false;
        infoPanel.SetActive(false);
        StartCoroutine(DepartAndLoad(next));
    }

    // ESC menüsündeki "Yeniden Başlat": Map_7'nin başı, Map_7'ye girildiğindeki portakal ve puanla (ceza yok)
    void RestartLevel()
    {
        PlayerPrefs.SetInt(Map7_Session.KeyOranges, PlayerPrefs.GetInt(Map7_Session.KeyEntryOranges(levelNumber), 0));
        PlayerPrefs.SetInt(Map7_Session.KeyScore, PlayerPrefs.GetInt(Map7_Session.KeyEntryScore(levelNumber), 0));
        PlayerPrefs.SetInt(Map7_Session.KeyHealth, Map7_Session.MaxHealth);
        PlayerPrefs.SetInt(Map7_Session.KeyArrivingByFall, 0);
        PlayerPrefs.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ---------- Düşüşle geçiş (Map4'teki gibi; Map7_FallFx) ----------

    // Çıkış: oyuncu deliğe düşer, karanlıkta düşer, sonraki harita gökten düşerek başlar
    IEnumerator DepartAndLoad(string next)
    {
        Map7_FallFx fx = Map7_FallFx.Create();
        if (player != null) yield return fx.Depart(player, null, true);
        Map7_Session.SaveForNextLevel(true);
        SceneManager.LoadScene(next);
    }

    // Giriş: oyuncu başlangıç noktasının 30 m üstünden düşer, kamera gözüne girer, oyun başlar
    IEnumerator ArriveByFall()
    {
        running = false;
        Map7_FallFx fx = Map7_FallFx.Create();
        fx.SetFade(1f);
        yield return null;   // kamera ve oyuncu yerine otursun
        if (player != null)
        {
            Vector3 feet = Map7_FallFx.Feet(player);
            float yaw = player.transform.eulerAngles.y;
            Camera main = Camera.main;
            Vector3 eye = main != null ? main.transform.position : player.transform.position + Vector3.up * 0.8f;
            Quaternion eyeRot = main != null ? main.transform.rotation : Quaternion.Euler(0f, yaw, 0f);
            yield return fx.Arrive(player, null, feet, yaw, eye, eyeRot);
        }
        Destroy(fx.gameObject);
        running = true;
    }

    IEnumerator Fade(float to, float seconds)
    {
        float from = fade.color.a;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
        {
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t));
            yield return null;
        }
        fade.color = new Color(0f, 0f, 0f, to);
    }

    // ---------- Arayüz ----------

    void BuildUi()
    {
        GameObject cGo = new GameObject("Map7_DesignHud", typeof(RectTransform));
        cGo.layer = LayerMask.NameToLayer("UI");
        cGo.transform.SetParent(transform, false);
        canvas = cGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        cGo.AddComponent<GraphicRaycaster>();

        Transform c = cGo.transform;

        // hasar kırmızısı (en altta)
        flash = MakeImage(c, "DamageFlash", new Color(0.8f, 0f, 0f, 0f));
        Stretch((RectTransform)flash.transform);

        scoreText = MakeText(c, "Puan", "Puan 0", new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(500f, 70f), 46, TextAlignmentOptions.MidlineLeft, Color.white);
        timeText = MakeText(c, "Sure", "0:00", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 70f), 46, TextAlignmentOptions.Center, Color.white);
        orangeText = MakeText(c, "Portakal", "Portakal  0", new Vector2(0f, 0f), new Vector2(40f, 120f), new Vector2(500f, 70f), 48, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.62f, 0.15f));
        healthText = MakeText(c, "Can", "Can 100", new Vector2(0f, 0f), new Vector2(40f, 82f), new Vector2(300f, 40f), 30, TextAlignmentOptions.MidlineLeft, Color.white);

        // can çubuğu
        Image bg = MakeImage(c, "CanBar", new Color(0f, 0f, 0f, 0.6f));
        RectTransform bgRt = (RectTransform)bg.transform;
        Place(bgRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(420f, 34f));
        Image fill = MakeImage(bg.transform, "Dolgu", new Color(0.25f, 0.85f, 0.35f, 1f));
        healthFill = (RectTransform)fill.transform;
        healthFill.anchorMin = new Vector2(0f, 0f);
        healthFill.anchorMax = new Vector2(1f, 1f);
        healthFill.offsetMin = new Vector2(4f, 4f);
        healthFill.offsetMax = new Vector2(-4f, -4f);

        messageText = MakeText(c, "Mesaj", "", new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1500f, 260f), 64, TextAlignmentOptions.Center, Color.white);

        // siyah geçiş
        fade = MakeImage(c, "Fade", new Color(0f, 0f, 0f, 0f));
        Stretch((RectTransform)fade.transform);

        BuildInfoPanel(c);
    }

    void BuildInfoPanel(Transform c)
    {
        Image panel = MakeImage(c, "BilgiEkrani", new Color(0f, 0f, 0f, 0.85f));
        Stretch((RectTransform)panel.transform);
        panel.raycastTarget = true;
        infoPanel = panel.gameObject;

        infoText = MakeText(panel.transform, "Bilgi", "", new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1500f, 700f), 44, TextAlignmentOptions.Center, Color.white);

        Image btn = MakeImage(panel.transform, "DevamButonu", new Color(1f, 0.62f, 0.15f, 1f));
        btn.raycastTarget = true;
        Place((RectTransform)btn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -400f), new Vector2(520f, 100f));
        Button b = btn.gameObject.AddComponent<Button>();
        b.targetGraphic = btn;
        b.onClick.AddListener(Continue);
        TMP_Text label = MakeText(btn.transform, "Yazi", "Devam  [Enter]", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 100f), 44, TextAlignmentOptions.Center, new Color32(0x1C, 0x1F, 0x26, 255));
        label.outlineWidth = 0f;

        infoPanel.SetActive(false);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text MakeText(Transform parent, string name, string content, Vector2 anchor, Vector2 pos, Vector2 size,
        float fontSize, TextAlignmentOptions align, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.richText = true;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(0, 0, 0, 200);
        return tmp;
    }
}
