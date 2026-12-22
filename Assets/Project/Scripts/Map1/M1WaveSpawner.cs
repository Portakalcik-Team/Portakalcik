using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// W11: DALGALAR. Belirli saniyelerde kapılardan (Gates) kardan adamlar çıkar, geç gelenler daha hızlıdır.
// BOŞ bir objeye ekle ("Waves"). Gates listesine 3 boş obje sürükle (labirentte zeminde, oyuncunun başlangıcından uzakta).
// Ekrana "Sonraki dalga" geri sayımı ve uyarı yazısı çizer (OnGUI), uyarı sesini oyuncunun SFX hoparlöründen çalar.

public enum M1EnemyKind { Diken, Yarasa, Tilki, Golem, Muhafiz }   // adı M1Enemy'nin tür kontrolüne uyar

// Zorluk eğrisinin bir satırı: ne zaman, hangi tür, kaç tane, ne kadar hızlı
[System.Serializable]
public class M1Wave
{
    public float startTime = 10f;           // turun kaçıncı saniyesinde
    public M1EnemyKind kind = M1EnemyKind.Diken;
    public int count = 2;                   // kaç düşman
    public float speedFactor = 1f;          // türün hızıyla çarpılır
}

public class M1WaveSpawner : MonoBehaviour
{
    [SerializeField] private Transform[] gates;                 // düşmanların çıkacağı yerler
    [SerializeField] private AudioClip warnSound;               // uyarı sesi (örn. M1_Audio'daki hit)

    // Zorluk eğrisi: yükselir, sonra tutar (merdiven). Inspector'dan değiştirilir.
    [SerializeField] private M1Wave[] waves = new M1Wave[]
    {
        new M1Wave { startTime = 10f, kind = M1EnemyKind.Diken, count = 2, speedFactor = 1.0f },
        new M1Wave { startTime = 35f, kind = M1EnemyKind.Tilki, count = 2, speedFactor = 1.0f },
        new M1Wave { startTime = 60f, kind = M1EnemyKind.Yarasa, count = 2, speedFactor = 1.2f },
    };

    // Sahneye elle bir şey eklemeden, sadece Map_1 açılınca kendini kurar.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoInstall()
    {
        if (SceneManager.GetActiveScene().name != "Map_1") return;     // başka haritalara dokunma
        if (FindFirstObjectByType<M1WaveSpawner>() != null) return;    // elle eklediysen onu kullan
        new GameObject("Waves").AddComponent<M1WaveSpawner>();
    }

    private M1PlayerSound sfx;
    private AudioSource speaker;     // oyuncunun hoparlörü (zaten SFX grubuna bağlı)
    private float clock;             // tur başladığından beri saniye
    private int next;                // sıradaki dalga: 0 = ilk
    private float bannerUntil;       // uyarı yazısı bu saniyeye kadar görünür
    private string bannerText = "";

    void Start()
    {
        sfx = FindFirstObjectByType<M1PlayerSound>();
        if (sfx != null) speaker = sfx.GetComponent<AudioSource>();
        if (gates == null || gates.Length == 0) gates = AutoGates();
    }

    // Gates boşsa: labirentteki "Path_" zemin parçalarından oyuncudan uzak, birbirinden ayrı 3 tane seç
    Transform[] AutoGates()
    {
        var player = FindFirstObjectByType<M1PlayerTrigger>();
        Vector3 pp = player != null ? player.transform.position : Vector3.zero;

        var all = new List<Transform>();
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Path_") && (t.position - pp).magnitude > 12f) all.Add(t);

        var picked = new List<Transform>();
        // en uzaktan başla, her yeni kapı öncekilerden en az 9 m uzakta olsun
        all.Sort((a, b) => (b.position - pp).sqrMagnitude.CompareTo((a.position - pp).sqrMagnitude));
        foreach (var t in all)
        {
            bool far = true;
            foreach (var q in picked) if ((q.position - t.position).magnitude < 9f) { far = false; break; }
            if (far) picked.Add(t);
            if (picked.Count == 3) break;
        }
        if (picked.Count == 0) Debug.LogWarning("M1WaveSpawner: kapı bulunamadı (Path_ parçası yok), Gates'i elle doldur.");
        return picked.ToArray();
    }

    void Update()
    {
        if (M1PlayerTrigger.Stopped) return;       // tur bitti: saat de durur

        clock += Time.deltaTime;
        if (next >= waves.Length) return;          // tüm dalgalar çıktı
        if (clock < waves[next].startTime) return; // henüz zamanı değil

        SpawnWave(waves[next]);
        next++;

        // oyuncuyu uyar: yazı + ses
        bannerText = "DALGA " + next + "/" + waves.Length + "!";
        bannerUntil = clock + 2.5f;
        if (speaker != null && warnSound != null) speaker.PlayOneShot(warnSound);
        else if (sfx != null) sfx.EnemyHit();       // ses atanmadıysa oyuncunun hazır sesi çalar
    }

    // count tane düşman, sırayla kapılardan: 0, 1, 2, 0, 1, 2 ...
    void SpawnWave(M1Wave wave)
    {
        if (gates == null || gates.Length == 0) { Debug.LogWarning("M1WaveSpawner: Gates listesi boş!"); return; }

        for (int i = 0; i < wave.count; i++)
        {
            Transform gate = gates[i % gates.Length];
            if (gate == null) continue;

            // kapının altındaki zemini bul (kapı havada kalmış olsa da düşman zeminde başlar)
            Vector3 p = gate.position;
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
                p.y = hit.point.y;

            // Sahnedeki küp düşmanlarla aynı başlangıç: küp + M1Enemy (gövdeyi kendi kurar)
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = wave.kind.ToString();                 // M1Enemy türü addan tanır
            go.transform.position = p + Vector3.up * 0.5f;  // küpün alt yüzü zeminde

            M1Enemy e = go.AddComponent<M1Enemy>();
            e.speed *= wave.speedFactor;
            e.wanderRadius = 60f;                           // dalga düşmanları tüm labirenti gezer

            if (M1Feedback.Instance != null)
                M1Feedback.Instance.Celebrate(p + Vector3.up * 1.3f, "Dalga!", new Color(0.6f, 0.85f, 1f));
        }
    }

    // ---------- Ekran yazıları ----------
    void OnGUI()
    {
        if (waves == null || waves.Length == 0) return;

        var small = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
        string line = next < waves.Length
            ? "Sonraki dalga: " + Mathf.CeilToInt(Mathf.Max(0f, waves[next].startTime - clock)) + " sn"
            : "Son dalga geldi!";
        Label(new Rect(Screen.width - 330, 12, 310, 34), line, small, Color.white);

        if (clock < bannerUntil && !M1PlayerTrigger.Stopped)
        {
            var big = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
            Label(new Rect(0, 90, Screen.width, 70), bannerText, big, new Color(1f, 0.85f, 0.3f));
        }
    }

    // gölgeli yazı: açık/koyu zeminde okunur
    static void Label(Rect r, string text, GUIStyle style, Color color)
    {
        style.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
        style.normal.textColor = color;
        GUI.Label(r, text, style);
    }

    // Scene görünümünde kapıları kırmızı küre olarak göster
    void OnDrawGizmos()
    {
        if (gates == null) return;
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.9f);
        foreach (var g in gates)
            if (g != null) Gizmos.DrawWireSphere(g.position + Vector3.up * 0.5f, 0.6f);
    }
}
