using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Oyun başlayınca (MapGenerator haritayı kurduktan sonra) çalışır:
//  - zamanın aktığından emin olur ve sahnedeki Map7_Round + Canvas HUD'u hazırlar (W07),
//  - çıkış objesine Map7_ExitZone bağlar (W07),
//  - tüm ağaçlara "normal" meyve verisini atar ve düşmana en yakın ağaçları Altın Portakal ağacına çevirir (W06).
// Harita yazısına ve MapGenerator'a dokunmaz.
public class Map7_LevelSetup : MonoBehaviour
{
    [SerializeField] private Map7_FruitData normalData;      // Map7_FD_Normal
    [SerializeField] private Map7_FruitData goldenData;      // Map7_FD_Golden
    [SerializeField] private int goldenTreeCount = 2;        // kaç ağaç Altın olsun
    [SerializeField] private float maxEnemyDistance = 12f;   // düşmana en fazla bu kadar yakın (metre) ağaçlar adaydır
    [SerializeField] private int goldenFruitCount = 3;       // Altın ağaçta kalan meyve sayısı (nadir)

    [Header("Dalgalar (W11) — zorluk eğrisi: yüksel, sonra sabit kal")]
    [SerializeField] private Map7_Wave[] waves =
    {
        new Map7_Wave(10f, 1, 3f),     // 0:10  1 düşman
        new Map7_Wave(35f, 2, 3.5f),   // 0:35  2 düşman, biraz hızlı
        new Map7_Wave(60f, 2, 4.2f),   // 1:00  2 düşman, en hızlı
    };
    [SerializeField] private float enemySightRange = 8f;     // dalga düşmanı bu mesafede görür
    [SerializeField] private float enemyLoseRange = 12f;     // bu mesafeden uzaksa pes eder
    [SerializeField] private int patrolPointCount = 8;       // labirente yayılan devriye noktası sayısı

    [Header("Tasarım dökümanı kuralları (Portakalcik_Oyun_Tasarimi.md) — açıkken W6/W7/W11 ödev kuralları kapanır")]
    [SerializeField] private bool designRules = true;
    [SerializeField] private int levelNumber = 7;            // Seviye 7: Zigzag Kabusu
    [SerializeField] private int levelOrangeTotal = 73;      // Bölüm 4: seviyedeki toplam portakal
    [SerializeField] private float parSeconds = 660f;        // Bölüm 5.3: (120 + 30×(seviye−1)) × ölçek(2.2) sn

    // Tasarım kuralları Awake'te açılır: diğer scriptlerin Start'ından önce hazır olsun
    void Awake()
    {
        Map7_Session.Design = designRules;
        if (!designRules) return;
        Map7_Session.LoadForLevel();                 // önceki haritadan gelen portakal/puan/can
        Map7_Session.RecordEntry(levelNumber);       // ölüm kuralı: bu seviyeye girerkenki değerler
    }

    IEnumerator Start()
    {
        Time.timeScale = 1f;   // önceki turdan donuk kaldıysa düzelt
        if (GetComponent<Map7_Score>() == null) gameObject.AddComponent<Map7_Score>();

        // Map7_Round + Canvas HUD sahnede yoksa kur
        Map7_Round round = Map7_Round.EnsureInScene();

        // MapGenerator ve ağaçların Start'ları bitsin diye iki kare bekle
        yield return null;
        yield return null;
        Setup(round);

        // W11: altın ağaçlar seçildikten sonra dalga sistemini kur (şablon düşmanlar etkilenmesin).
        // Tasarım kurallarında dalga yoktur; canavarlar haritadadır.
        if (!designRules)
            Map7_WaveSpawner.Begin(waves, enemySightRange, enemyLoseRange, patrolPointCount);
    }

    void Setup(Map7_Round round)
    {
        // Karanlık labirent atmosferini uygula (MapGenerator Path_ zeminlerini ürettikten sonra)
        Map7_DarkAtmosphere dark = FindFirstObjectByType<Map7_DarkAtmosphere>();
        if (dark == null && round != null) dark = round.gameObject.AddComponent<Map7_DarkAtmosphere>();
        if (dark != null) dark.ApplyAtmosphere();

        // Çıkış objesine Map7_ExitZone bağla (oyuncu ulaşınca oyun bitsin)
        foreach (Map7_PropLook prop in FindObjectsByType<Map7_PropLook>(FindObjectsSortMode.None))
        {
            if (prop.Kind != Map7_PropKind.Exit) continue;
            Map7_ExitZone ez = prop.GetComponent<Map7_ExitZone>();
            if (ez == null) ez = prop.gameObject.AddComponent<Map7_ExitZone>();
            ez.Configure(round);
            Map7_ThirdPersonCamera.PlaceOverviewNearExit(prop.transform.position);
        }

        if (designRules)
        {
            SetupDesign();
            return;
        }

        Map7_FruitPickup[] all = FindObjectsByType<Map7_FruitPickup>(FindObjectsSortMode.None);
        Map7_EnemyLook[] enemies = FindObjectsByType<Map7_EnemyLook>(FindObjectsSortMode.None);

        // Gövdedeki kapalı kopyaları atla; sadece gerçek ağaçlar
        List<Map7_FruitPickup> trees = new List<Map7_FruitPickup>();
        foreach (Map7_FruitPickup p in all)
            if (p.enabled) trees.Add(p);

        // Hepsine normal veri
        foreach (Map7_FruitPickup t in trees)
            t.SetDataIfEmpty(normalData);

        if (goldenData == null || enemies.Length == 0)
        {
            Debug.LogWarning("[Map7] Altın ağaç yapılmadı: goldenData veya düşman yok.");
            return;
        }

        // Her ağacın en yakın düşmana uzaklığı (yatay düzlemde)
        List<KeyValuePair<float, Map7_FruitPickup>> ranked = new List<KeyValuePair<float, Map7_FruitPickup>>();
        foreach (Map7_FruitPickup t in trees)
        {
            float best = float.MaxValue;
            foreach (Map7_EnemyLook e in enemies)
            {
                Vector3 d = t.transform.position - e.transform.position;
                d.y = 0f;
                best = Mathf.Min(best, d.magnitude);
            }
            ranked.Add(new KeyValuePair<float, Map7_FruitPickup>(best, t));
        }
        ranked.Sort((a, b) => a.Key.CompareTo(b.Key));

        int made = 0;
        foreach (KeyValuePair<float, Map7_FruitPickup> r in ranked)
        {
            if (made >= goldenTreeCount) break;
            if (r.Key > maxEnemyDistance) break;   // sıralı olduğu için kalanlar da uzak

            r.Value.MakeGolden(goldenData, goldenFruitCount);
            Debug.Log("[Map7] Altın Portakal ağacı: " + r.Value.name + "  (en yakın düşmana " + r.Key.ToString("0.0") + " m)");
            made++;
        }
        if (made == 0) Debug.LogWarning("[Map7] Düşmana yakın ağaç bulunamadı: maxEnemyDistance'ı büyüt.");
    }

    // ---------- Tasarım dökümanı kuralları ----------

    // NavMesh'i üretir; canavarlara davranış, ağaçlara verim verir; seviye akışını (can, süre, çıkış, harita) başlatır.
    void SetupDesign()
    {
        // Eski ödev ağaç scripti (3 çeşit meyve, yeniden büyüme) kapanır
        foreach (Map7_FruitPickup p in FindObjectsByType<Map7_FruitPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            p.enabled = false;

        MapGenerator gen = FindFirstObjectByType<MapGenerator>();
        GameObject mapGo = GameObject.Find("GeneratedMap");
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (gen == null || mapGo == null || player == null)
        {
            Debug.LogError("[Map7] Tasarım kuralları kurulamadı: MapGenerator, GeneratedMap veya Player yok.");
            return;
        }

        Map7_MapInfo info = Map7_MapInfo.Parse(gen.mapText, gen.cellSize);

        // Döküman Bölüm 7 & 8.3: dıştan dışa tam 85.8 × 85.8 m ve duvar yüksekliği 3.5 m
        FitMapTilesToExactScale(mapGo.transform, gen.cellSize, 3.5f);

        // 1) NavMesh (canavarlar bunun üstünde yürür)
        GameObject nav = new GameObject("Map7_NavMesh");
        bool navOk = nav.AddComponent<Map7_NavMeshHolder>().Build(mapGo.transform);

        // 2) Canavarlar: HP, hasar, hız tasarım dökümanından
        int monsters = 0;
        if (navOk)
        {
            foreach (Map7_EnemyLook look in FindObjectsByType<Map7_EnemyLook>(FindObjectsSortMode.None))
            {
                Map7_Monster m = look.GetComponent<Map7_Monster>();
                if (m == null) m = look.gameObject.AddComponent<Map7_Monster>();
                if (m.Setup(levelNumber)) monsters++;
            }
        }

        // 3) Ağaçlar: korunan ağaç = bekçileri öldürmek için gereken portakal + 2, kalanı serbest ağaçlara dağıtılır
        Dictionary<Vector2Int, int> yields = info.TreeYields(levelNumber, levelOrangeTotal);
        int trees = 0, total = 0;
        Transform treeRoot = mapGo.transform.Find("Trees");
        if (treeRoot != null)
        {
            foreach (Transform t in treeRoot)
            {
                string[] parts = t.name.Split('_');
                if (parts.Length < 3) continue;
                int row, col;
                if (!int.TryParse(parts[parts.Length - 2], out row) || !int.TryParse(parts[parts.Length - 1], out col)) continue;
                int yield;
                if (!yields.TryGetValue(new Vector2Int(row, col), out yield)) continue;

                Map7_OrangeTree tree = t.GetComponent<Map7_OrangeTree>();
                if (tree == null) tree = t.gameObject.AddComponent<Map7_OrangeTree>();
                tree.Setup(yield);
                trees++;
                total += yield;
            }
        }

        // 4) Seviye akışı: can, par süresi, çıkış bilgi ekranı, mini harita
        Vector3 exitWorld = Vector3.zero;
        foreach (Map7_PropLook prop in FindObjectsByType<Map7_PropLook>(FindObjectsSortMode.None))
            if (prop.Kind == Map7_PropKind.Exit) { exitWorld = prop.transform.position; break; }

        Map7_Level.Begin(player, levelNumber, parSeconds, levelOrangeTotal, trees, monsters, info, exitWorld);
        Debug.Log("[Map7] Tasarım kuralları hazır: " + monsters + " canavar, " + trees + " ağaç (" + total + " portakal), par " + parSeconds + " sn.");
    }

    static void FitMapTilesToExactScale(Transform mapRoot, float cell, float wallHeight)
    {
        Transform walls = mapRoot.Find("Walls");
        if (walls != null)
        {
            foreach (Transform w in walls)
            {
                Vector3 p = w.localPosition;
                w.localPosition = new Vector3(p.x, wallHeight * 0.5f, p.z);
                w.localScale = new Vector3(cell, wallHeight, cell);
            }
        }
        Transform paths = mapRoot.Find("Paths");
        if (paths != null)
        {
            foreach (Transform pt in paths)
                pt.localScale = new Vector3(cell, 0.1f, cell);
        }
    }
}
