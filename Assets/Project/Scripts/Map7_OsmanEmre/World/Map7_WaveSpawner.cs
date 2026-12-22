using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

// Dalga gönderici (W11): labirentten NavMesh üretir, oyuncudan uzak 3 "kapı" ve 8 devriye noktası seçer,
// sonra Map7_Wave satırlarına göre 10 / 35 / 60. saniyelerde yeni düşmanlar gönderir.
// Her dalga HUD'da ("Dalga 2/3") ve ses + hafif sarsıntıyla duyurulur: zor ama adil.
// Harita değişse bile kapılar ve devriye noktaları yürünebilir hücrelerden otomatik seçilir.
public class Map7_WaveSpawner : MonoBehaviour
{
    private Map7_Wave[] waves;
    private float sightRange = 8f;
    private float loseRange = 12f;

    private readonly List<Vector3> gates = new List<Vector3>();
    private readonly List<Vector3> patrolPoints = new List<Vector3>();
    private readonly List<GameObject> templates = new List<GameObject>();
    private float heightAboveFloor = 0.5f;

    private TMP_Text waveText;
    private float clock;
    private int next;
    private bool ready;

    // Map7_LevelSetup çağırır (labirent üretildikten sonra)
    public static Map7_WaveSpawner Begin(Map7_Wave[] waveRows, float sight, float lose, int patrolCount)
    {
        GameObject go = new GameObject("Map7_Waves");
        Map7_WaveSpawner sp = go.AddComponent<Map7_WaveSpawner>();
        sp.Init(waveRows, sight, lose, patrolCount);
        return sp;
    }

    void Init(Map7_Wave[] waveRows, float sight, float lose, int patrolCount)
    {
        waves = waveRows;
        sightRange = sight;
        loseRange = lose;

        GameObject mapGo = GameObject.Find("GeneratedMap");
        GameObject playerGo = GameObject.FindGameObjectWithTag("Player");
        if (mapGo == null || playerGo == null || waves == null || waves.Length == 0)
        {
            Debug.LogWarning("[Map7] Dalga sistemi kurulamadı: GeneratedMap, Player veya dalga listesi yok.");
            return;
        }

        // 1) NavMesh
        Map7_NavMeshHolder holder = gameObject.AddComponent<Map7_NavMeshHolder>();
        if (!holder.Build(mapGo.transform)) return;

        // 2) Oyuncudan ulaşılabilen zemin hücreleri
        NavMeshHit hit;
        if (!NavMesh.SamplePosition(playerGo.transform.position, out hit, 6f, NavMesh.AllAreas))
        {
            Debug.LogWarning("[Map7] Oyuncu NavMesh üzerinde değil.");
            return;
        }
        Vector3 playerNav = hit.position;

        Transform exit = null;
        foreach (Map7_PropLook prop in FindObjectsByType<Map7_PropLook>(FindObjectsSortMode.None))
            if (prop.Kind == Map7_PropKind.Exit) { exit = prop.transform; break; }

        List<Vector3> cells = new List<Vector3>();
        Transform paths = mapGo.transform.Find("Paths");
        if (paths != null)
        {
            NavMeshPath path = new NavMeshPath();
            foreach (Transform c in paths)
            {
                if (!NavMesh.SamplePosition(c.position + Vector3.up * 0.5f, out hit, 2f, NavMesh.AllAreas)) continue;
                if (!NavMesh.CalculatePath(playerNav, hit.position, NavMesh.AllAreas, path)) continue;
                if (path.status != NavMeshPathStatus.PathComplete) continue;
                cells.Add(hit.position);
            }
        }
        if (cells.Count < 4)
        {
            Debug.LogWarning("[Map7] Ulaşılabilir zemin hücresi bulunamadı.");
            return;
        }

        // 3) Kapılar: oyuncudan ve çıkıştan uzak, birbirinden uzak 3 hücre
        List<Vector3> gateCandidates = new List<Vector3>();
        foreach (Vector3 c in cells)
        {
            if (Flat(c, playerNav) < 15f) continue;
            if (exit != null && Flat(c, exit.position) < 8f) continue;
            gateCandidates.Add(c);
        }
        if (gateCandidates.Count < 3) gateCandidates = cells;
        gates.AddRange(Spread(gateCandidates, new List<Vector3> { playerNav }, 3));

        // 4) Devriye noktaları: labirente yayılmış hücreler (kapılardan da uzak)
        patrolPoints.AddRange(Spread(cells, new List<Vector3>(gates), Mathf.Max(3, patrolCount)));

        // 5) Şablonlar: sahnedeki düşman türlerinden her birinin pasif bir kopyası
        MakeTemplates();
        if (templates.Count == 0)
        {
            Debug.LogWarning("[Map7] Dalga için şablon düşman bulunamadı (haritada 1-4 sembolü yok).");
            return;
        }

        // 6) HUD satırı
        waveText = MakeWaveText();
        ready = true;
        Debug.Log("[Map7] Dalga sistemi hazır: " + gates.Count + " kapı, " + patrolPoints.Count + " devriye noktası, " +
                  waves.Length + " dalga.");
    }

    void MakeTemplates()
    {
        HashSet<string> seen = new HashSet<string>();
        foreach (Map7_EnemyLook look in FindObjectsByType<Map7_EnemyLook>(FindObjectsSortMode.None))
        {
            string key = look.name.Split('_')[0];
            if (seen.Contains(key)) continue;
            seen.Add(key);

            // Zeminden ne kadar yukarıda duruyor (böcek 0.5, yarasa 1): ajanın baseOffset'i
            NavMeshHit h;
            if (templates.Count == 0 && NavMesh.SamplePosition(look.transform.position, out h, 3f, NavMesh.AllAreas))
                heightAboveFloor = Mathf.Clamp(look.transform.position.y - h.position.y, 0.2f, 2f);

            GameObject t = Instantiate(look.gameObject, transform);
            t.name = key;
            // Sabit çizgide gidip gelen / dönen / sallanan hareket scriptleri dalga düşmanında olmaz
            foreach (MonoBehaviour m in t.GetComponents<MonoBehaviour>())
                if (m is Map7_Patroller || m is Map7_Spinner || m is Map7_Bobber) Destroy(m);
            t.SetActive(false);
            templates.Add(t);
        }
    }

    void Update()
    {
        if (!ready) return;

        clock += Time.deltaTime;

        if (next < waves.Length && clock >= waves[next].startTime)
        {
            SpawnWave(waves[next], next);
            next++;
            Map7_AudioManager.PlayWaveWarning();
            Map7_CameraShake.Shake(0.25f);
        }

        UpdateHud();
    }

    void UpdateHud()
    {
        if (waveText == null) return;

        string line = next == 0 ? "" : "Dalga " + next + "/" + waves.Length;
        if (next < waves.Length)
        {
            int left = Mathf.CeilToInt(waves[next].startTime - clock);
            string countdown = "Sonraki " + (left / 60) + ":" + (left % 60).ToString("00");
            line = line.Length > 0 ? line + "\n" + countdown : countdown;
        }
        waveText.text = line;
    }

    // count düşman, sırayla her kapıdan: kapı 0, 1, 2, 0, 1, 2 ...
    void SpawnWave(Map7_Wave wave, int waveIndex)
    {
        for (int i = 0; i < wave.count; i++)
        {
            Vector3 gate = gates[i % gates.Count];
            GameObject template = templates[(waveIndex + i) % templates.Count];

            // Aynı kapıdan çıkanlar üst üste binmesin
            Vector3 jitter = new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f)) * (i / gates.Count);
            Vector3 pos = gate + jitter;
            NavMeshHit h;
            if (NavMesh.SamplePosition(pos, out h, 2f, NavMesh.AllAreas)) pos = h.position;

            GameObject e = Instantiate(template, pos, Quaternion.identity);
            e.name = template.name + "_Dalga" + (waveIndex + 1);

            NavMeshAgent agent = e.AddComponent<NavMeshAgent>();
            agent.baseOffset = heightAboveFloor;
            agent.radius = 0.4f;
            agent.height = 1.8f;
            agent.speed = wave.speed;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;
            agent.stoppingDistance = 0f;

            Map7_Enemy brain = e.AddComponent<Map7_Enemy>();
            brain.Setup(patrolPoints, wave.speed, sightRange, loseRange);

            e.SetActive(true);
        }
    }

    // ---------- Yardımcılar ----------

    static float Flat(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // En-uzak-nokta örneklemesi: her seçimde, önceki seçimlere ve tohumlara en uzak hücreyi al
    static List<Vector3> Spread(List<Vector3> cells, List<Vector3> seeds, int count)
    {
        List<Vector3> picked = new List<Vector3>();
        List<Vector3> refs = new List<Vector3>(seeds);
        for (int n = 0; n < count && n < cells.Count; n++)
        {
            Vector3 best = cells[0];
            float bestD = -1f;
            foreach (Vector3 c in cells)
            {
                float d = float.MaxValue;
                foreach (Vector3 r in refs) d = Mathf.Min(d, Flat(c, r));
                if (d > bestD) { bestD = d; best = c; }
            }
            picked.Add(best);
            refs.Add(best);
        }
        return picked;
    }

    // Sağ üst köşede "Dalga 2/3" satırı (TimeText'in sağında)
    static TMP_Text MakeWaveText()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return null;

        Transform existing = canvas.transform.Find("WaveText");
        if (existing != null && existing.GetComponent<TMP_Text>() != null)
            return existing.GetComponent<TMP_Text>();

        GameObject go = new GameObject("WaveText", typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-40f, -40f);
        rt.sizeDelta = new Vector2(420f, 120f);

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = "";
        tmp.fontSize = 40;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.TopRight;
        tmp.color = new Color(1f, 0.55f, 0.45f);
        tmp.raycastTarget = false;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(0, 0, 0, 200);
        return tmp;
    }
}
