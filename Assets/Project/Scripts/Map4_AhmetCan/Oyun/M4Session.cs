using UnityEngine;
using UnityEngine.SceneManagement;

// AI NOTU: Map4'e özel. Haritalar arasında ORTAK KOD YOK; veri yalnızca PlayerPrefs anahtarlarıyla taşınır
//          (anahtarlar tasarım dökümanındaki "Haritalar arası veri" bölümünde ve aşağıda). Kendi haritanda aynı
//          anahtarları kendi kodunla oku/yaz; bu sınıfı kopyalarsan önekini değiştir (ör. M7Session).
/// <summary>
/// Map4'ün oyun durumu: portakal, puan, can. Seviye içinde static alanlarda tutulur; harita değişirken
/// ortak anahtarlarla PlayerPrefs'e yazılır, yeni harita aynı anahtarlardan okur.
///   Portakalcik_Portakal, Portakalcik_Puan, Portakalcik_Can : bir sonraki haritaya giden değerler
///   Portakalcik_DususlaGeldi                                 : 1 = önceki harita düşüşle bitti (gökten düşerek gir)
///   Portakalcik_Giris_N_Portakal, Portakalcik_Giris_N_Puan   : N. seviyeye girilirkenki değerler (ölüm kuralı)
/// Editörde doğrudan Map_4'ten başlanırsa önceki oyunun kayıtları okunmaz: 0 portakal, 0 puan, tam can.
/// </summary>
public static class M4Session
{
    public const int MaxHealth = 100;

    public const string KeyOranges = "Portakalcik_Portakal";
    public const string KeyScore = "Portakalcik_Puan";
    public const string KeyHealth = "Portakalcik_Can";
    public const string KeyArrivingByFall = "Portakalcik_DususlaGeldi";
    public static string KeyEntryOranges(int level) => "Portakalcik_Giris_" + level + "_Portakal";
    public static string KeyEntryScore(int level) => "Portakalcik_Giris_" + level + "_Puan";

    public static int Oranges { get; private set; }
    public static int Score { get; private set; }
    public static int Health { get; private set; } = MaxHealth;

    // Önceki harita düşüşle bittiyse yeni harita açılışta düşme animasyonunu oynatır.
    public static bool ArrivingByFall { get; set; }

    // Bu çalıştırmada başka bir sahneden mi gelindi? (ilk sahne yüklenince sayılır; ilk sahnenin Awake'i 0 görür)
    private static int scenesLoaded;

    public static void AddOranges(int amount)
    {
        Oranges = Mathf.Max(0, Oranges + amount);
    }

    // Atış için bir portakal harca. Stok boşsa false döner.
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

    // ---------- Haritalar arası veri (ortak anahtarlar) ----------

    // Seviye açılırken (M4Level.Awake): başka haritadan gelindiyse anahtarlardan oku, değilse yeni oyun.
    public static void LoadForLevel()
    {
        bool arrived = scenesLoaded > 0;
        Oranges = arrived ? PlayerPrefs.GetInt(KeyOranges, 0) : 0;
        Score = arrived ? PlayerPrefs.GetInt(KeyScore, 0) : 0;
        Health = arrived ? Mathf.Clamp(PlayerPrefs.GetInt(KeyHealth, MaxHealth), 1, MaxHealth) : MaxHealth;
        ArrivingByFall = arrived && PlayerPrefs.GetInt(KeyArrivingByFall, 0) == 1;
        PlayerPrefs.SetInt(KeyArrivingByFall, 0);
        if (!arrived)                                                       // oyun burada başladı: önceki oyunun giriş kayıtları geçersiz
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
    // Seviye 1'de (ve eğitimde) ölünce aynı seviyenin başı. Puan 0'ın altına inmez. Dönüş: yeniden başlanacak seviye.
    // Değerler ortak anahtarlara yazılır; alt seviyenin haritası kendi koduyla okur.
    public static int ApplyDeath(int diedLevel)
    {
        int target = diedLevel <= 1 ? diedLevel : diedLevel - 1;
        // alt seviye bu oyunda oynanmadıysa (ör. editörde doğrudan Map_4'ten başlandı) bu seviyenin girişi kullanılır
        int source = PlayerPrefs.HasKey(KeyEntryOranges(target)) ? target : diedLevel;
        int penalty = diedLevel >= 1 ? diedLevel * 50 : 0;   // eğitimde ceza yok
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
        scenesLoaded = 0;
        SceneManager.sceneLoaded -= CountScene;
        SceneManager.sceneLoaded += CountScene;
    }

    private static void CountScene(Scene scene, LoadSceneMode mode) => scenesLoaded++;
}
