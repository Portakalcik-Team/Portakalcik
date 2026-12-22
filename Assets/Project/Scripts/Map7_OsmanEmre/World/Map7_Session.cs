using UnityEngine;
using UnityEngine.SceneManagement;

// Map 7'ye özel oyun durumu (Portakalcık_Oyun_Tasarimi.md kuralları): portakal, puan, can.
// Haritalar arasında ORTAK KOD YOK; veri yalnızca ortak PlayerPrefs anahtarlarıyla taşınır
// (AGENTS.md "Haritalar arası veri"). Bu sınıf Map4'ün M4Session'ından kopyalanıp Map7_ öneki verilmiştir.
public static class Map7_Session
{
    public const int MaxHealth = 100;

    public const string KeyOranges = "Portakalcik_Portakal";
    public const string KeyScore = "Portakalcik_Puan";
    public const string KeyHealth = "Portakalcik_Can";
    public const string KeyArrivingByFall = "Portakalcik_DususlaGeldi";
    public static string KeyEntryOranges(int level) { return "Portakalcik_Giris_" + level + "_Portakal"; }
    public static string KeyEntryScore(int level) { return "Portakalcik_Giris_" + level + "_Puan"; }

    // true: tasarım dökümanının kuralları (tek portakal, 100 can, ölünce Map_6, par süresi bonusu).
    // false: eski haftalık ödev kuralları (90 sn tur sayacı, 3 çeşit meyve, dalgalar). Map7_LevelSetup ayarlar.
    public static bool Design { get; set; }

    public static int Oranges { get; private set; }
    public static int Score { get; private set; }
    public static int Health { get; private set; } = MaxHealth;
    public static bool ArrivingByFall { get; set; }

    private static int scenesLoaded;   // bu çalıştırmada başka bir sahneden mi gelindi?

    public static void AddOranges(int amount)
    {
        Oranges = Mathf.Max(0, Oranges + amount);
    }

    // Atış için bir portakal harca. Stok boşsa false.
    public static bool UseOrange()
    {
        if (Oranges <= 0) return false;
        Oranges--;
        return true;
    }

    public static void AddScore(int points)
    {
        Score = Mathf.Max(0, Score + points);
    }

    public static void Damage(int amount)
    {
        Health = Mathf.Clamp(Health - amount, 0, MaxHealth);
    }

    public static void RestoreHealth()
    {
        Health = MaxHealth;
    }

    // ---------- Haritalar arası veri ----------

    // Seviye açılırken: başka haritadan gelindiyse anahtarlardan oku, değilse yeni oyun (0 portakal, 0 puan, tam can).
    // Not: Player_Prefab MapGenerator.Start() içinde üretildiği için Scene Reload açıksa ilk sahnede scenesLoaded = 1 olur.
    public static void LoadForLevel()
    {
#if UNITY_EDITOR
        bool noSceneReload = UnityEditor.EditorSettings.enterPlayModeOptionsEnabled &&
            (UnityEditor.EditorSettings.enterPlayModeOptions & UnityEditor.EnterPlayModeOptions.DisableSceneReload) != 0;
        bool arrived = noSceneReload ? scenesLoaded > 0 : scenesLoaded > 1;
#else
        bool arrived = scenesLoaded > 1;
#endif
        Oranges = arrived ? PlayerPrefs.GetInt(KeyOranges, 0) : 0;
        Score = arrived ? PlayerPrefs.GetInt(KeyScore, 0) : 0;
        Health = arrived ? Mathf.Clamp(PlayerPrefs.GetInt(KeyHealth, MaxHealth), 1, MaxHealth) : MaxHealth;
        ArrivingByFall = arrived && PlayerPrefs.GetInt(KeyArrivingByFall, 0) == 1;
        PlayerPrefs.SetInt(KeyArrivingByFall, 0);
        if (!arrived)   // oyun burada başladı: önceki oyunun giriş kayıtları geçersiz
            for (int level = 0; level <= 10; level++)
            {
                PlayerPrefs.DeleteKey(KeyEntryOranges(level));
                PlayerPrefs.DeleteKey(KeyEntryScore(level));
            }
    }

    // Bu seviyeye girerkenki portakal ve puan (bir üst seviyede ölen oyuncu buraya bu değerlerle döner).
    public static void RecordEntry(int level)
    {
        PlayerPrefs.SetInt(KeyEntryOranges(level), Oranges);
        PlayerPrefs.SetInt(KeyEntryScore(level), Score);
        PlayerPrefs.Save();
    }

    // Çıkışta: bir sonraki harita bu değerlerle başlar.
    public static void SaveForNextLevel(bool byFall)
    {
        PlayerPrefs.SetInt(KeyOranges, Oranges);
        PlayerPrefs.SetInt(KeyScore, Score);
        PlayerPrefs.SetInt(KeyHealth, Health);
        PlayerPrefs.SetInt(KeyArrivingByFall, byFall ? 1 : 0);
        PlayerPrefs.Save();
    }

    // ---------- Ölüm kuralı (tasarım dökümanı 2.4) ----------

    // N. seviyede ölünce: N−1'in başından, o seviyeye girildiğindeki portakal ve puanla; puandan N × 50 düşülür.
    // Seviye 1'de aynı seviye. Puan 0'ın altına inmez. Dönüş: yeniden başlanacak seviye.
    public static int ApplyDeath(int diedLevel)
    {
        int target = diedLevel <= 1 ? diedLevel : diedLevel - 1;
        int source = PlayerPrefs.HasKey(KeyEntryOranges(target)) ? target : diedLevel;
        int penalty = diedLevel >= 1 ? diedLevel * 50 : 0;
        Oranges = PlayerPrefs.GetInt(KeyEntryOranges(source), 0);
        Score = Mathf.Max(0, PlayerPrefs.GetInt(KeyEntryScore(source), 0) - penalty);
        Health = MaxHealth;
        SaveForNextLevel(false);
        return target;
    }

    // Domain Reload kapalıysa static değerler Play'ler arasında kalır; her Play'de sıfırla.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Oranges = 0;
        Score = 0;
        Health = MaxHealth;
        ArrivingByFall = false;
        Design = false;
        scenesLoaded = 0;
        SceneManager.sceneLoaded -= CountScene;
        SceneManager.sceneLoaded += CountScene;
    }

    private static void CountScene(Scene scene, LoadSceneMode mode)
    {
        scenesLoaded++;
    }
}
