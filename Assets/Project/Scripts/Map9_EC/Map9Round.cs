using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Seviye 9: seviyenin yöneticisi (Hafta 7'deki turdan büyüdü) — tasarım dökümanının kuralları:
//   süre: par 936 sn (15:36), geri sayım yok, game over yok — çıkışa ulaşınca seviye biter
//   çıkışta puan: tamamlama 500 + 9 × 100 = 1.400 · süre bonusu max(0, par − geçen) × 3 (canavar puanı öldürünce eklenir)
//   bilgi ekranı: canavar ve ağaç sayıları, seviye puanı, Seviye 10'a giden portakal → Devam: Map_10
//   ölüm: Seviye 8'in başına döner, puandan 9 × 50 düşer
public class Map9Round : MonoBehaviour
{
    public static Map9Round Current { get; private set; }

    [SerializeField] private float parTime = 936f;          // 2.6 × 360 sn (döküman 5.3)
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private Map9LevelComplete levelComplete;   // bilgi ekranı (Hafta 10'un tebrik ekranı)
    [SerializeField] private Map9WaveSpawner waves;
    [SerializeField] private GameObject player;

    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");
    private float elapsed;
    private bool running = true;
    private int monstersTotal;
    private int monstersKilled;
    private int monsterPoints;
    private int treesTotal;
    private int treesEmptied;
    private int orangesAtStart;
    private bool arriveByFall;

    public int CompletionPoints { get { return 500 + Map9Session.Level * 100; } }

    void Awake()
    {
        Current = this;
        Map9Session.LoadForLevel();   // Map_8'den gelindiyse portakal, puan, can (ortak anahtarlar)
        Map9Session.RecordEntry();    // ölüm kuralı: Seviye 10'da ölen buraya bu değerlerle döner
        orangesAtStart = Map9Session.Oranges;
        // önceki harita "düşerek gel" dediyse: gökten düşüş animasyonu (Map9FallFx), Start'ta başlar
        arriveByFall = Map9Session.ArrivingByFall && player != null;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    void Start()
    {
        monstersTotal = FindObjectsByType<Map9Monster>().Length + (waves != null ? waves.TotalCount() : 0);
        treesTotal = FindObjectsByType<Map9FruitTree>().Length;
        Cursor.lockState = CursorLockMode.Locked;
        ShowHud();
        if (arriveByFall) StartCoroutine(ArriveByFall());
        // ESC menüsü (Map9PauseMenu): yalnızca oyun akarken açılır (bilgi ekranında zaman durur, açılmaz)
        Map9PauseMenu.Create(() => running, RestartLevel, () => player).transform.SetParent(transform, false);
    }

    // ESC menüsündeki "Yeniden Başlat": Map_9'un başı, Map_9'a girildiğindeki portakal ve puanla (ceza yok)
    private void RestartLevel()
    {
        PlayerPrefs.SetInt(Map9Session.KeyOranges, PlayerPrefs.GetInt(Map9Session.KeyEntryOranges(Map9Session.Level), 0));
        PlayerPrefs.SetInt(Map9Session.KeyScore, PlayerPrefs.GetInt(Map9Session.KeyEntryScore(Map9Session.Level), 0));
        PlayerPrefs.SetInt(Map9Session.KeyHealth, Map9Session.MaxHealth);
        PlayerPrefs.SetInt(Map9Session.KeyArrivingByFall, 0);
        PlayerPrefs.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void Update()
    {
        if (!running) return;
        elapsed += Time.deltaTime;
        ShowHud();
    }

    public void MonsterKilled(int points)
    {
        monstersKilled++;
        monsterPoints += points;
    }

    public void TreeEmptied()
    {
        treesEmptied++;
    }

    // çıkış bunu çağırır
    public void ExitReached()
    {
        if (!running) return;
        running = false;

        int timeBonus = Mathf.Max(0, Mathf.FloorToInt(parTime - elapsed)) * 3;
        Map9Session.AddScore(CompletionPoints + timeBonus);
        int levelPoints = CompletionPoints + timeBonus + monsterPoints;
        ShowHud();

        string info =
            "Süre " + Clock(elapsed) + "   ·   Par " + Clock(parTime) + "\n" +
            "Canavar " + monstersKilled + "/" + monstersTotal + "   ·   Ağaç " + treesEmptied + "/" + treesTotal + "\n\n" +
            "Tamamlama  +" + CompletionPoints.ToString("N0", Turkish) + "\n" +
            "Süre bonusu  +" + timeBonus.ToString("N0", Turkish) + "\n" +
            "Canavar puanı  +" + monsterPoints.ToString("N0", Turkish) + "\n" +
            "<b>Seviye puanı  " + levelPoints.ToString("N0", Turkish) + "</b>   ·   Toplam " + Map9Session.Score.ToString("N0", Turkish) + "\n\n" +
            "Seviye 10'a giden portakal: <b>" + Map9Session.Oranges + "</b>";

        Time.timeScale = 0f;
        levelComplete.Show(info, levelPoints);
    }

    // bilgi ekranındaki "Devam"
    public void GoToNextLevel()
    {
        Time.timeScale = 1f;
        string next = "Map_" + (Map9Session.Level + 1);
        if (!Application.CanStreamedLevelBeLoaded(next))
        {
            Debug.LogError(next + " Build Settings'te yok: Map_9 baştan başlıyor.");
            next = SceneManager.GetActiveScene().name;
        }
        if (levelComplete != null) levelComplete.gameObject.SetActive(false);
        StartCoroutine(DepartAndLoad(next));
    }

    // ---------- düşüşle geçiş (Map4'teki gibi; Map9FallFx) ----------

    // çıkış: oyuncu deliğe düşer, karanlıkta düşer; Map_10 gökten düşerek başlar
    private IEnumerator DepartAndLoad(string next)
    {
        Map9FallFx fx = Map9FallFx.Create();
        if (player != null) yield return fx.Depart(player, null, true);
        Map9Session.SaveForNextLevel(true);
        SceneManager.LoadScene(next);
    }

    // giriş: başlangıç noktasının 30 m üstünden düşer, kamera gözüne girer, sonra oyun (süre) başlar
    private IEnumerator ArriveByFall()
    {
        running = false;
        Map9FallFx fx = Map9FallFx.Create();
        fx.SetFade(1f);
        yield return null;
        Vector3 feet = Map9FallFx.Feet(player);
        float yaw = player.transform.eulerAngles.y;
        Camera main = Camera.main;
        Vector3 eye = main != null ? main.transform.position : player.transform.position + Vector3.up * 0.8f;
        Quaternion eyeRot = main != null ? main.transform.rotation : Quaternion.Euler(0f, yaw, 0f);
        yield return fx.Arrive(player, null, feet, yaw, eye, eyeRot);
        Destroy(fx.gameObject);
        running = true;
    }

    // can 0 olunca Map9Health çağırır
    public void PlayerDied()
    {
        if (!running) return;
        running = false;
        StartCoroutine(Die());
    }

    private IEnumerator Die()
    {
        if (player != null) player.SetActive(false);   // ölü oyuncu yürümesin, canavarlar vurmayı bıraksın
        if (Map9Hud.Current != null)
            Map9Hud.Current.ShowMessage("Öldün!\n<size=60%>Seviye " + (Map9Session.Level - 1) + "'e geri dönüyorsun   −" + (Map9Session.Level * 50) + " puan</size>");
        yield return new WaitForSecondsRealtime(2.5f);
        string scene = Map9Session.ApplyDeath();
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError(scene + " Build Settings'te yok: Map_9 baştan başlıyor.");
            scene = SceneManager.GetActiveScene().name;
        }
        SceneManager.LoadScene(scene);
    }

    void ShowHud()
    {
        scoreText.text = "Puan " + Map9Session.Score.ToString("N0", Turkish);
        timeText.text = Clock(elapsed) + " <size=60%>/ " + Clock(parTime) + "</size>";
        // par geçildi: süre bonusu bitti — saat kırmızı
        timeText.color = elapsed > parTime ? new Color32(0xFF, 0x4D, 0x4D, 255) : Color.white;
    }

    private static string Clock(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return s / 60 + ":" + (s % 60).ToString("00");
    }
}
