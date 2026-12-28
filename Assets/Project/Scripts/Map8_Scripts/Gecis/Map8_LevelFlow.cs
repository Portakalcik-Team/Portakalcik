using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Map8'e özel kopya (Map4'ün M4Session + M4Level kurallarından). Haritalar arasında ORTAK KOD YOK; veri yalnızca
// ortak PlayerPrefs anahtarlarıyla geçer (tasarım dökümanı 2.7). Haritaya bağlanan kısım: Map8_LevelFlowHarita.cs
/// <summary>
/// Map8'in seviye akışı. Sahne açılınca kendiliğinden kurulur (sahneye bir şey eklemek gerekmez).
///   Açılış : başka haritadan gelindiyse portakal/puan/can ortak anahtarlardan okunur ve haritaya verilir;
///            önceki harita düşüşle bittiyse oyuncu gökten düşerek gelir.
///   Çıkış  : ExitReached() → oyuncu deliğe düşer → değerler yazılır → Map_<N+1> yüklenir (Seviye 10'da oyun sonu).
///   Ölüm   : PlayerDied() → bir alt seviyenin başına, o seviyeye girildiğindeki portakal/puanla; puandan N × 50 düşülür.
///            Seviye 1'de aynı seviye, 0 portakal 0 puan. Puan 0'ın altına inmez.
/// Editörde doğrudan bu sahneden başlanırsa önceki oyunun kayıtları okunmaz: 0 portakal, 0 puan, 100 can.
/// </summary>
public partial class Map8_LevelFlow : MonoBehaviour
{
    public static readonly int Level = 8;
    public const int LastLevel = 10;
    public const int MaxHealth = 100;
    const string SceneName = "Map_8";

    public const string KeyOranges = "Portakalcik_Portakal";
    public const string KeyScore = "Portakalcik_Puan";
    public const string KeyHealth = "Portakalcik_Can";
    public const string KeyArrivingByFall = "Portakalcik_DususlaGeldi";
    public static string KeyEntryOranges(int level) { return "Portakalcik_Giris_" + level + "_Portakal"; }
    public static string KeyEntryScore(int level) { return "Portakalcik_Giris_" + level + "_Puan"; }

    // Oturum değerleri (seviye içinde haritanın kendi sistemleri tutar; geçişte buraya alınır)
    public static int Oranges { get; set; }
    public static int Score { get; set; }
    public static int Health { get; private set; } = MaxHealth;

    public static Map8_LevelFlow Current { get; private set; }
    // Oyun akıyor mu? (geçiş/ölüm animasyonunda false). Akış kurulmadıysa true sayılır.
    public static bool Running { get { return Current == null || Current.running; } }
    public GameObject Player { get { return player; } }

    private static bool started;   // Play'in ilk sahnesi işlendi mi
    private static bool arrivingByFall;

    private bool running;
    private GameObject player;
    private Map8_FallFx fx;

    // ---------- Kendiliğinden kurulum ----------

    // Domain Reload kapalı: static değerler her Play'de sıfırlanır
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Oranges = 0;
        Score = 0;
        Health = MaxHealth;
        arrivingByFall = false;
        started = false;
        Current = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Play'in ilk sahnesi (Scene Reload kapalıyken sceneLoaded gelmeyebilir): doğrudan buradan başlandı, eski kayıt okunmaz
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnPlayStarted()
    {
        started = true;
        if (Current == null && SceneManager.GetActiveScene().name == SceneName) Begin(false);
    }

    // Sonraki her sahne yüklemesi: başka haritadan gelindi
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!started) return;   // ilk sahne: OnPlayStarted kurar
        if (mode != LoadSceneMode.Single || scene.name != SceneName) return;
        if (Current != null && Current.gameObject.scene == scene) return;   // bu sahne için zaten kuruldu
        Begin(true);
    }

    private static void Begin(bool arrived)
    {
        LoadSession(arrived);
        new GameObject("Map8_LevelFlow").AddComponent<Map8_LevelFlow>();
    }

    void Awake()
    {
        Current = this;
        fx = Map8_FallFx.Create();
        fx.transform.SetParent(transform, false);
        // ESC menüsü: yalnızca oyun akarken açılır (geçişte, ölümde değil)
        Map8_PauseMenu menu = Map8_PauseMenu.Create(() => running, RestartLevel, () => player);
        menu.transform.SetParent(transform, false);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    IEnumerator Start()
    {
        bool fall = arrivingByFall;
        arrivingByFall = false;
        if (fall) fx.SetFade(1f);
        yield return null;   // haritanın kendi Start'ları değerlerini kursun, sonra üstüne yazılır

        player = FindPlayer();
        if (player == null)
        {
            Debug.LogError("Map8_LevelFlow: oyuncu bulunamadı, geçiş çalışmaz. Map8_LevelFlowHarita.FindPlayer'a bak.");
            fx.SetFade(0f);
            running = true;
            yield break;
        }

        PushToMap();
        if (UsesFlowHealth) fx.ShowHealth(Health, MaxHealth);

        if (fall)
        {
            Vector3 feet = Map8_FallFx.Feet(player);
            float yaw = player.transform.eulerAngles.y;
            Camera main = Camera.main;
            Vector3 eye = main != null ? main.transform.position : player.transform.position + Vector3.up * 0.8f;
            Quaternion eyeRot = main != null ? main.transform.rotation : Quaternion.Euler(0f, yaw, 0f);
            yield return fx.Arrive(player, FallCharacter(), feet, yaw, eye, eyeRot);
            if (UsesFlowHealth) fx.ShowHealth(Health, MaxHealth);
        }
        running = true;
    }

    // ---------- Haritanın çağırdıkları ----------

    // Oyuncu çıkışa ulaştı
    public static void ExitReached()
    {
        if (Current == null || !Current.running) return;
        Current.running = false;
        Current.PullFromMap();
        Current.StopMap();
        if (Level >= LastLevel)
        {
            Current.Finish();
            return;
        }
        Current.StartCoroutine(Current.Depart());
    }

    // Oyuncunun canı bitti
    public static void PlayerDied()
    {
        if (Current == null || !Current.running) return;
        Current.running = false;
        Current.PullFromMap();
        Current.StopMap();
        Current.StartCoroutine(Current.Die());
    }

    // Map4'teki can sistemi: canı bu dosyada tutulan haritalar (UsesFlowHealth) düşman vuruşunda çağırır.
    // Vuruşlar arası bekleme süresini her canavar kendisi tutar (Map4'teki M4MonsterAI gibi).
    public static void Damage(int amount)
    {
        if (Current == null || !Current.running || amount <= 0) return;
        Health = Mathf.Clamp(Health - amount, 0, MaxHealth);
        Current.fx.HurtFlash();
        Current.fx.ShowHealth(Health, MaxHealth);
        if (Health <= 0) PlayerDied();
    }

    public static void Heal(int amount)
    {
        Health = Mathf.Clamp(Health + amount, 0, MaxHealth);
        if (Current != null && Current.UsesFlowHealth) Current.fx.ShowHealth(Health, MaxHealth);
    }

    public bool IsPlayer(Collider other)
    {
        if (player == null || other == null) return false;
        GameObject go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        return go == player || go.transform.IsChildOf(player.transform);
    }

    // ---------- Akış ----------

    private IEnumerator Depart()
    {
        yield return null;   // çıkıştaki diğer scriptler bu karede işini bitirsin
        yield return fx.Depart(player, FallCharacter(), true);
        SaveForNextLevel(true);
        string next = "Map_" + (Level + 1);
        if (!Application.CanStreamedLevelBeLoaded(next))
        {
            Debug.LogError("Map8_LevelFlow: '" + next + "' sahnesi Build Settings'te yok.");
            fx.ShowMessage(next + " yüklenemedi (Build Settings)");
            yield break;
        }
        SceneManager.LoadScene(next);
    }

    private IEnumerator Die()
    {
        Time.timeScale = 1f;
        fx.Hide(player);   // ölü oyuncu yürümesin, canavarlar vurmayı bıraksın (kapatılmaz: scriptler onu bulmaya devam eder)
        int target = Level <= 1 ? Level : Level - 1;
        string penalty = Level >= 1 ? "   −" + (Level * 50) + " puan" : "";
        fx.ShowMessage("Öldün!\n<size=60%>" + (target == Level ? "Seviye " + target + " baştan başlıyor"
                                                                : "Seviye " + target + Dative(target) + " geri dönüyorsun") + penalty + "</size>");
        yield return new WaitForSecondsRealtime(2f);
        yield return fx.Fade(1f, 0.6f);

        ApplyDeath();
        string scene = target == Level ? SceneName : "Map_" + target;
        if (!Application.CanStreamedLevelBeLoaded(scene)) scene = SceneName;
        SceneManager.LoadScene(scene);
    }

    // ESC menüsündeki "Yeniden Başlat": bu haritanın başı, bu haritaya girildiğindeki portakal ve puanla (ceza yok)
    public static void RestartLevel()
    {
        Oranges = Level >= 1 ? PlayerPrefs.GetInt(KeyEntryOranges(Level), 0) : 0;
        Score = Level >= 1 ? PlayerPrefs.GetInt(KeyEntryScore(Level), 0) : 0;
        Health = MaxHealth;
        SaveForNextLevel(false);
        SceneManager.LoadScene(SceneName);
    }

    // Seviye 10'un çıkışı: kalan portakallar puana çevrilir (tasarım dökümanı 2.6)
    private void Finish()
    {
        Time.timeScale = 1f;
        int bonus = Oranges * 10;
        Score += bonus;
        Oranges = 0;
        fx.ShowMessage("Tebrikler! Son labirentten çıktın.\n<size=60%>Kalan portakallar +" + bonus + " puan   ·   Toplam puan: " + Score + "</size>");
    }

    // ---------- Haritalar arası veri (ortak anahtarlar) ----------

    private static void LoadSession(bool arrived)
    {
        Oranges = arrived ? PlayerPrefs.GetInt(KeyOranges, 0) : 0;
        Score = arrived ? PlayerPrefs.GetInt(KeyScore, 0) : 0;
        Health = arrived ? Mathf.Clamp(PlayerPrefs.GetInt(KeyHealth, MaxHealth), 1, MaxHealth) : MaxHealth;
        arrivingByFall = arrived && PlayerPrefs.GetInt(KeyArrivingByFall, 0) == 1;
        PlayerPrefs.SetInt(KeyArrivingByFall, 0);
        if (!arrived)   // oyun burada başladı: önceki oyunun giriş kayıtları geçersiz
            for (int level = 0; level <= LastLevel; level++)
            {
                PlayerPrefs.DeleteKey(KeyEntryOranges(level));
                PlayerPrefs.DeleteKey(KeyEntryScore(level));
            }
        if (Level <= 1)   // eğitim ve Seviye 1 her zaman 0 portakal, 0 puan, tam canla başlar (eğitim anahtar yazmaz)
        {
            Oranges = 0;
            Score = 0;
            Health = MaxHealth;
        }
        if (Level >= 1)   // ölüm kuralı: bu seviyeye girerkenki portakal ve puan (eğitim yazmaz)
        {
            PlayerPrefs.SetInt(KeyEntryOranges(Level), Oranges);
            PlayerPrefs.SetInt(KeyEntryScore(Level), Score);
        }
        PlayerPrefs.Save();
    }

    private static void SaveForNextLevel(bool byFall)
    {
        PlayerPrefs.SetInt(KeyOranges, Mathf.Max(0, Oranges));
        PlayerPrefs.SetInt(KeyScore, Mathf.Max(0, Score));
        PlayerPrefs.SetInt(KeyHealth, Mathf.Clamp(Health, 1, MaxHealth));
        PlayerPrefs.SetInt(KeyArrivingByFall, byFall ? 1 : 0);
        PlayerPrefs.Save();
    }

    // N. seviyede ölünce: N−1'in giriş değerleri, puandan N × 50 düşülür; Seviye 1'de aynı seviye.
    private static void ApplyDeath()
    {
        int target = Level <= 1 ? Level : Level - 1;
        // alt seviye bu oyunda oynanmadıysa (editörde doğrudan bu haritadan başlandı) bu seviyenin girişi kullanılır
        int source = PlayerPrefs.HasKey(KeyEntryOranges(target)) ? target : Level;
        int penalty = Level >= 1 ? Level * 50 : 0;
        Oranges = PlayerPrefs.GetInt(KeyEntryOranges(source), 0);
        Score = Mathf.Max(0, PlayerPrefs.GetInt(KeyEntryScore(source), 0) - penalty);
        if (target <= 1) { Oranges = 0; Score = 0; }
        Health = MaxHealth;
        SaveForNextLevel(false);
    }

    // Türkçe yönelme eki: 1'e, 2'ye, 6'ya, 9'a, 10'a
    private static string Dative(int n)
    {
        string[] ek = { "'a", "'e", "'ye", "'e", "'e", "'e", "'ya", "'ye", "'e", "'a", "'a" };
        return n >= 0 && n < ek.Length ? ek[n] : "'e";
    }
}
