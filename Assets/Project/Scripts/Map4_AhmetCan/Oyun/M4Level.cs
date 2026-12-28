using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// AI NOTU: Map4'e özel (ortak değil). Kurulum: Tools → Map4 → HUD ve Geçişi Kur. Haritalar arası veri yalnızca
//          M4Session'daki ortak PlayerPrefs anahtarlarıyla geçer; kendi haritan için kopyalarsan önekini değiştir.
/// <summary>
/// Map4'te bir tane bulunur (M4_HUD prefab'ının kökünde).
/// Seviyenin süresini tutar ve haritalar arası düşme geçişini yönetir:
///   Çıkış → oyuncu yere açılan deliğe düşer → karanlıkta düşüş → sonraki harita yüklenir
///   → oyuncu gökten başlangıç noktasına düşer → kamera gözüne girer → oyun başlar.
/// Seviye 10'un çıkışında düşüş olmaz.
/// </summary>
public class M4Level : MonoBehaviour
{
    public const int LastLevel = 10;

    [Header("Seviye")]
    [Tooltip("0 bırakılırsa sahne adından okunur (Map_4 → 4).")]
    [SerializeField] private int levelNumber;
    [Tooltip("Boş bırakılırsa Map_<seviye+1>.")]
    [SerializeField] private string nextSceneName;

    [Header("Sahne referansları")]
    [SerializeField] private GameObject player;
    [Tooltip("Birinci şahıs kameranın bağlı olduğu göz noktası. Boşsa oyuncunun 0.8 m üstü.")]
    [SerializeField] private Transform playerHead;
    [Tooltip("Geçişte düşen karakterin görünüşü: sahnedeki oyuncu modeli ya da bir prefab. Her harita kendi karakterini koyar. Boşsa basit bir insan çizilir.")]
    [SerializeField] private GameObject fallCharacter;
    [SerializeField] private Transform exit;
    [SerializeField] private M4GameHUD hud;

    [Header("Düşüş")]
    [SerializeField] private float arrivalHeight = 30f;   // yeni haritada gökten düşülen yükseklik (m)
    [SerializeField] private float voidDuration = 1.8f;   // iki harita arasındaki karanlık düşüş (s)

    // Projede Domain/Scene Reload kapalı: static alan Play'ler arasında boşa düşebilir, gerekirse sahneden bulunur.
    private static M4Level current;
    public static M4Level Current
    {
        get
        {
            if (current == null) current = FindAnyObjectByType<M4Level>();
            return current;
        }
    }

    public int LevelNumber => levelNumber;
    public float Elapsed { get; private set; }   // bu seviyede geçen süre; düşüş animasyonları sayılmaz
    public bool Running { get; private set; }
    public GameObject Player => player;
    public Transform Exit => exit;

    private Vector3 startFeet;
    private float startYaw;
    private Vector3 eyePosition;

    void Awake()
    {
        current = this;
        if (levelNumber <= 0) levelNumber = ParseLevel(SceneManager.GetActiveScene().name);
        M4Session.LoadForLevel();             // önceki haritadan gelen portakal/puan/can (ortak anahtarlar)
        M4Session.RecordEntry(levelNumber);   // ölüm kuralı: bu seviyeye girerkenki portakal ve puan
        if (hud == null) hud = GetComponent<M4GameHUD>();
        // ESC menüsü (M4PauseMenu): yalnızca oyun akarken açılır (düşüşte, ölümde değil)
        M4PauseMenu.Create(() => Running, RestartLevel, () => player).transform.SetParent(transform, false);

        if (player == null)
        {
            Debug.LogError("M4Level: Player atanmamış. Tools → Map4 → HUD ve Geçişi Kur'u çalıştır.");
            Running = true;
            return;
        }

        // başlangıç noktasını oyuncu kapanmadan önce kaydet
        startFeet = Feet();
        startYaw = player.transform.eulerAngles.y;
        eyePosition = playerHead != null ? playerHead.position : player.transform.position + Vector3.up * 0.8f;

        if (M4Session.ArrivingByFall)
        {
            M4Session.ArrivingByFall = false;
            player.SetActive(false);
            StartCoroutine(Arrive());
        }
        else
        {
            Running = true;
        }
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    void Update()
    {
        if (Running) Elapsed += Time.deltaTime;
    }

    public bool IsPlayer(Collider other)
    {
        if (player == null) return false;
        GameObject go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        return go == player || go.transform.IsChildOf(player.transform);
    }

    public void ExitReached() => ExitReached(true);

    // openHole = false: çıkışın kendisi bir delik/girdapsa (ör. Map4'ün kum girdabı) yere siyah delik çizilmez,
    // düşen kişi doğrudan zeminin altına iner.
    public void ExitReached(bool openHole)
    {
        if (!Running) return;
        Running = false;

        if (levelNumber >= LastLevel)
        {
            hud.ShowMessage("Tebrikler! Son labirentten çıktın.");
            return;
        }
        StartCoroutine(Depart(openHole));
    }

    // Can 0'a inince canavar çağırır. Ölüm kuralı (dökümandaki 2.4): bir alt seviyenin başından,
    // o seviyeye girildiğindeki portakal ve puanla; puandan ölünen seviye × 50 düşülür. Seviye 1'de aynı seviye.
    public void PlayerDied()
    {
        if (!Running) return;
        Running = false;
        StartCoroutine(Die());
    }

    private IEnumerator Die()
    {
        if (player != null) player.SetActive(false);   // ölü oyuncu yürümesin, canavarlar vurmayı bıraksın
        int target = levelNumber <= 1 ? levelNumber : levelNumber - 1;
        string penalty = levelNumber >= 1 ? "   −" + (levelNumber * 50) + " puan" : "";
        hud.ShowMessage("Öldün!\n<size=60%>" + (target == levelNumber ? "Seviye " + target + " baştan başlıyor" : "Seviye " + target + Dative(target) + " geri dönüyorsun") + penalty + "</size>");
        yield return new WaitForSeconds(2f);
        yield return hud.Fade(1f, 0.6f);

        M4Session.ApplyDeath(levelNumber);
        string scene = target == levelNumber ? SceneManager.GetActiveScene().name : "Map_" + target;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("M4Level: '" + scene + "' Build Settings'te yok; aynı seviye yeniden başlıyor.");
            scene = SceneManager.GetActiveScene().name;
        }
        SceneManager.LoadScene(scene);
    }

    // ESC menüsündeki "Yeniden Başlat": Map_4'ün başı, Map_4'e girildiğindeki portakal ve puanla (ceza yok)
    private void RestartLevel()
    {
        PlayerPrefs.SetInt(M4Session.KeyOranges, PlayerPrefs.GetInt(M4Session.KeyEntryOranges(levelNumber), 0));
        PlayerPrefs.SetInt(M4Session.KeyScore, PlayerPrefs.GetInt(M4Session.KeyEntryScore(levelNumber), 0));
        PlayerPrefs.SetInt(M4Session.KeyHealth, M4Session.MaxHealth);
        PlayerPrefs.SetInt(M4Session.KeyArrivingByFall, 0);
        PlayerPrefs.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ---------- Çıkış: deliğe düş ----------

    private IEnumerator Depart(bool openHole)
    {
        yield return null;   // çıkıştaki diğer scriptler (ör. M4FinishZone) bu karede işini bitirsin

        Vector3 feet = Feet();
        float yaw = player.transform.eulerAngles.y;
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        Camera cam = CreateFallCamera();
        player.SetActive(false);
        hud.SetGameplayVisible(false);

        M4FallingHuman human = M4FallingHuman.Create(feet, yaw, fallCharacter);
        GameObject hole = openHole ? CreateHole(feet) : null;

        // 1) kamera gözden çıkıp yukarı kalkar, ayağın altında delik açılır
        Vector3 fromPos = cam.transform.position;
        Quaternion fromRot = cam.transform.rotation;
        Vector3 toPos = feet - forward * 0.8f + Vector3.up * 5.5f;   // koridorun tam üstü: duvarlar görüşü kapatmaz
        Quaternion toRot = Quaternion.LookRotation(feet - toPos, forward);
        human.gameObject.SetActive(false);   // kamera henüz kafanın içinde
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            if (t > 0.25f) human.gameObject.SetActive(true);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, e), Quaternion.Slerp(fromRot, toRot, e));
            float size = 2.6f * Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f);
            if (hole != null) hole.transform.localScale = new Vector3(size, 0.005f, size);
            yield return null;
        }

        // 2) düşüş: yerçekimiyle hızlanır, zemin delikten görünmez olur
        human.pose = M4FallingHuman.Pose.Flail;
        float speed = 0f;
        bool fading = false;
        for (float t = 0f; t < 1.3f; t += Time.deltaTime)
        {
            speed += 9.81f * Time.deltaTime;
            human.transform.position += Vector3.down * speed * Time.deltaTime;
            human.tilt = Mathf.Clamp01(t / 1.2f);
            cam.transform.rotation = Quaternion.LookRotation(human.transform.position - cam.transform.position, forward);
            if (!fading && human.transform.position.y < feet.y - 1f)
            {
                fading = true;
                StartCoroutine(hud.Fade(1f, 0.35f));
            }
            yield return null;
        }
        if (!fading) yield return hud.Fade(1f, 0.35f);
        if (hole != null) Destroy(hole);

        // 3) iki harita arası: karanlıkta düşüş, etrafta yukarı akan çizgiler
        yield return FallThroughVoid(cam, human, yaw);

        string next = string.IsNullOrEmpty(nextSceneName) ? "Map_" + (levelNumber + 1) : nextSceneName;
        if (!Application.CanStreamedLevelBeLoaded(next))
        {
            Debug.LogError("M4Level: '" + next + "' sahnesi Build Settings'te yok. Tools → Map4 → HUD ve Geçişi Kur ekler.");
            hud.ShowMessage(next + " yüklenemedi (Build Settings)");
            yield return hud.Fade(0f, 0.3f);
            yield break;
        }
        M4Session.SaveForNextLevel(true);     // sonraki harita bu değerlerle, gökten düşerek başlar
        SceneManager.LoadScene(next);
    }

    private IEnumerator FallThroughVoid(Camera cam, M4FallingHuman human, float yaw)
    {
        Vector3 center = new Vector3(0f, -2000f, 0f);   // haritanın çok altında, boş bir yer
        human.transform.position = center;
        human.tilt = 1f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.03f, 0.1f);
        cam.transform.SetPositionAndRotation(center + Vector3.up * 4f, Quaternion.Euler(90f, yaw, 0f));

        Transform[] lines = CreateSpeedLines(center, 40);
        StartCoroutine(hud.Fade(0f, 0.3f));
        bool fadingOut = false;
        for (float t = 0f; t < voidDuration; t += Time.deltaTime)
        {
            human.transform.Rotate(0f, 50f * Time.deltaTime, 0f, Space.World);
            foreach (Transform line in lines)
            {
                Vector3 p = line.position + Vector3.up * 30f * Time.deltaTime;
                if (p.y > center.y + 3.5f) p.y -= 20f;   // kameranın arkasına geçen çizgi aşağıdan tekrar gelir
                line.position = p;
            }
            if (!fadingOut && t > voidDuration - 0.35f)
            {
                fadingOut = true;
                StartCoroutine(hud.Fade(1f, 0.35f));
            }
            yield return null;
        }
    }

    // ---------- Giriş: gökten başlangıca düş ----------

    private IEnumerator Arrive()
    {
        hud.SetGameplayVisible(false);
        hud.SetFade(1f);
        yield return null;   // sahnedeki her şey Start'ını çalıştırsın

        M4Session.RestoreHealth();
        Vector3 forward = Quaternion.Euler(0f, startYaw, 0f) * Vector3.forward;
        Camera cam = CreateFallCamera();
        M4FallingHuman human = M4FallingHuman.Create(startFeet + Vector3.up * arrivalHeight, startYaw, fallCharacter);
        human.pose = M4FallingHuman.Pose.Flail;
        human.tilt = 1f;
        cam.transform.SetPositionAndRotation(human.transform.position + Vector3.up * 5f, Quaternion.Euler(90f, startYaw, 0f));
        StartCoroutine(hud.Fade(0f, 0.5f));

        // 1) düşüş: yere yaklaştıkça doğrulur, kamera yerden 7 m yukarıda durur
        float ground = startFeet.y + human.CenterHeight;
        float speed = 6f;
        while (true)
        {
            speed += 9.81f * Time.deltaTime;
            Vector3 p = human.transform.position;
            p.y = Mathf.Max(ground, p.y - speed * Time.deltaTime);
            human.transform.position = p;
            human.tilt = Mathf.Clamp01((p.y - ground) / 8f);

            Vector3 c = cam.transform.position;
            c.y = Mathf.Max(p.y + 5f, startFeet.y + 7f);
            cam.transform.SetPositionAndRotation(c, Quaternion.LookRotation(p - c, forward));
            if (p.y <= ground) break;
            yield return null;
        }

        // 2) iniş: basılır ve toparlanır
        human.pose = M4FallingHuman.Pose.Land;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
        {
            human.squash = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
            yield return null;
        }
        human.squash = 0f;
        human.pose = M4FallingHuman.Pose.Stand;

        // 3) kamera oyuncunun gözüne girer, kontrol oyuncuya geçer
        Vector3 fromPos = cam.transform.position;
        Quaternion fromRot = cam.transform.rotation;
        Quaternion eyeRot = Quaternion.Euler(0f, startYaw, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, eyePosition, e), Quaternion.Slerp(fromRot, eyeRot, e));
            if (t > 0.75f) human.gameObject.SetActive(false);   // kamera kafanın içine girmeden gizle
            yield return null;
        }

        Destroy(human.gameObject);
        player.SetActive(true);
        Destroy(cam.gameObject);
        hud.SetGameplayVisible(true);
        Running = true;
    }

    // ---------- Yardımcılar ----------

    // Ana kameranın üstüne çizen geçici kamera; Cinemachine'e dokunmadan kendi istediğimiz yere gider.
    private Camera CreateFallCamera()
    {
        Camera main = Camera.main;
        GameObject go = new GameObject("FallCamera");
        Camera cam = go.AddComponent<Camera>();
        if (main != null)
        {
            go.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation);
            cam.fieldOfView = main.fieldOfView;
            cam.depth = main.depth + 10f;
        }
        else
        {
            go.transform.SetPositionAndRotation(eyePosition, Quaternion.Euler(0f, startYaw, 0f));
            cam.depth = 10f;
        }
        cam.nearClipPlane = 0.05f;
        return cam;
    }

    private GameObject CreateHole(Vector3 feet)
    {
        GameObject hole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hole.name = "FallHole";
        Destroy(hole.GetComponent<Collider>());
        hole.transform.position = feet + Vector3.up * 0.03f;
        hole.transform.localScale = new Vector3(0f, 0.005f, 0f);
        hole.GetComponent<Renderer>().material = M4FallingHuman.MakeMaterial(Color.black);
        return hole;
    }

    private static Transform[] CreateSpeedLines(Vector3 center, int count)
    {
        Material material = M4FallingHuman.MakeMaterial(new Color(0.75f, 0.85f, 1f));
        Transform[] lines = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = "SpeedLine";
            Destroy(line.GetComponent<Collider>());
            line.GetComponent<Renderer>().material = material;
            Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(1.5f, 6f);
            line.transform.position = center + new Vector3(ring.x, Random.Range(-16.5f, 3.5f), ring.y);
            line.transform.localScale = new Vector3(0.04f, Random.Range(1.5f, 3.5f), 0.04f);
            lines[i] = line.transform;
        }
        return lines;
    }

    private Vector3 Feet()
    {
        Vector3 p = player.transform.position;
        Collider col = player.GetComponentInChildren<Collider>();
        if (col != null && col.enabled && col.bounds.size.y > 0f) p.y = col.bounds.min.y;
        else p.y -= 1f;
        return p;
    }

    // Türkçe yönelme eki: 1'e, 2'ye, 6'ya, 9'a, 10'a
    private static string Dative(int n)
    {
        string[] ek = { "'a", "'e", "'ye", "'e", "'e", "'e", "'ya", "'ye", "'e", "'a", "'a" };
        return n >= 0 && n < ek.Length ? ek[n] : "'e";
    }

    private static int ParseLevel(string sceneName)
    {
        int underscore = sceneName.LastIndexOf('_');
        return underscore >= 0 && int.TryParse(sceneName.Substring(underscore + 1), out int n) ? n : 0;
    }
}
