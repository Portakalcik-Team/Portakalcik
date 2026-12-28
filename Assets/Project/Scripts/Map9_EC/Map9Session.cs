using UnityEngine;
using UnityEngine.SceneManagement;

// Seviye 9: oyunun durumu — portakal (cephane), puan, can.
// Haritalar arasında ORTAK KOD YOK: değerler yalnızca tasarım dökümanındaki (2.7) ortak PlayerPrefs anahtarlarıyla geçer.
// Okuma/yazma kuralı Map4'ün örneğiyle aynı (M4Session), kod bizim: kopyalandı, önek değişti.
public static class Map9Session
{
    public const int Level = 9;
    public const int MaxHealth = 100;

    // ortak anahtarlar (tasarım dökümanı 2.7)
    public const string KeyOranges = "Portakalcik_Portakal";
    public const string KeyScore = "Portakalcik_Puan";
    public const string KeyHealth = "Portakalcik_Can";
    public const string KeyArrivingByFall = "Portakalcik_DususlaGeldi";
    public static string KeyEntryOranges(int level) { return "Portakalcik_Giris_" + level + "_Portakal"; }
    public static string KeyEntryScore(int level) { return "Portakalcik_Giris_" + level + "_Puan"; }

    public static int Oranges { get; private set; }
    public static int Score { get; private set; }
    public static int Health { get; private set; } = MaxHealth;
    public static bool ArrivingByFall { get; private set; }

    // bu çalıştırmada başka sahneden mi gelindi? (editörde doğrudan Map_9'dan başlanırsa 0)
    private static int scenesLoaded;

    public static void AddOranges(int amount)
    {
        Oranges = Mathf.Max(0, Oranges + amount);
    }

    // atış için bir portakal harca — stok boşsa false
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

    // ---------- haritalar arası ----------

    // seviye açılırken (Map9Round.Awake): başka haritadan gelindiyse anahtarlardan oku, değilse 0 portakal · 0 puan · 100 can
    public static void LoadForLevel()
    {
        bool arrived = scenesLoaded > 0;   // sceneLoaded, Awake'ten SONRA sayılır: ilk sahnenin Awake'i 0 görür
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

    // bu seviyeye girerkenki portakal ve puan: Seviye 10'da ölen buraya bu değerlerle döner
    public static void RecordEntry()
    {
        PlayerPrefs.SetInt(KeyEntryOranges(Level), Oranges);
        PlayerPrefs.SetInt(KeyEntryScore(Level), Score);
        PlayerPrefs.Save();
    }

    // çıkışta: Map_10 bu değerlerle başlar (byFall: düşüşle çıkıldı, Map_10 gökten düşerek başlar; ölümde 0)
    public static void SaveForNextLevel(bool byFall = false)
    {
        PlayerPrefs.SetInt(KeyOranges, Oranges);
        PlayerPrefs.SetInt(KeyScore, Score);
        PlayerPrefs.SetInt(KeyHealth, Health);
        PlayerPrefs.SetInt(KeyArrivingByFall, byFall ? 1 : 0);
        PlayerPrefs.Save();
    }

    // ölüm kuralı (döküman 2.4): Seviye 8'in başına, 8'e girerkenki portakal ve puanla — puandan 9 × 50 düşülür
    // dönüş: yüklenecek sahne
    public static string ApplyDeath()
    {
        int target = Level - 1;
        // Seviye 8 bu oyunda oynanmadıysa (editörde doğrudan Map_9'dan başlandı) bu seviyenin girişi kullanılır
        int source = PlayerPrefs.HasKey(KeyEntryOranges(target)) ? target : Level;
        Oranges = PlayerPrefs.GetInt(KeyEntryOranges(source), 0);
        Score = Mathf.Max(0, PlayerPrefs.GetInt(KeyEntryScore(source), 0) - Level * 50);
        Health = MaxHealth;
        SaveForNextLevel();
        return "Map_" + target;
    }

    // Play Mode ayarlarında Domain Reload kapalı: static değerler Play'ler arasında kalır — her Play'de sıfırla
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Oranges = 0;
        Score = 0;
        Health = MaxHealth;
        ArrivingByFall = false;
        scenesLoaded = 0;
        SceneManager.sceneLoaded -= CountScene;
        SceneManager.sceneLoaded += CountScene;
    }

    private static void CountScene(Scene scene, LoadSceneMode mode)
    {
        scenesLoaded++;
    }
}
