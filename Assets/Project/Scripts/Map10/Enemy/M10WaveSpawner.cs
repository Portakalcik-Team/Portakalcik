using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Hafta 11 dalgalı canavar sistemi:
/// 3 kapıdan (Gate_1, Gate_2, Gate_3) belirlenen sürelerde artan sayı ve hızda canavar çıkarır,
/// HUD'da dalga bilgisi + sayaç ve uyarı sesi verir.
/// </summary>
public class M10WaveSpawner : MonoBehaviour
{
    public static M10WaveSpawner Instance { get; private set; }

    [Header("Dalga Zorluk Eğrisi (Rise, Then Hold)")]
    [SerializeField] private M10Wave[] waves = new M10Wave[]
    {
        new M10Wave(10f, 2, 3.1f),
        new M10Wave(38f, 3, 3.7f),
        new M10Wave(72f, 4, 4.4f)
    };

    [Header("Opsiyonel Özel Kapı ve Devriye Noktaları")]
    [SerializeField] private Transform[] gates;
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private GameObject monsterPrefabOverride;

    private float roundClock = 0f;
    private int nextWaveIndex = 0;
    private Vector3[] resolvedGatePositions;
    private float bannerTimer = 0f;
    private string bannerMessage = "";

    private Texture2D pillBgTex;
    private Texture2D accentTex;
    private Texture2D bannerBgTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public int CurrentWave => nextWaveIndex;
    public int TotalWaves => waves != null ? waves.Length : 0;

    public static M10WaveSpawner EnsureInstance()
    {
        if (Instance != null) return Instance;

        M10WaveSpawner existing = FindFirstObjectByType<M10WaveSpawner>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("M10Waves");
        Instance = go.AddComponent<M10WaveSpawner>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        roundClock = 0f;
        nextWaveIndex = 0;
    }

    void Start()
    {
        if (waves == null || waves.Length == 0)
        {
            waves = new M10Wave[]
            {
                new M10Wave(10f, 2, 3.1f),
                new M10Wave(38f, 3, 3.7f),
                new M10Wave(72f, 4, 4.4f)
            };
        }

        if (waves == null || waves.Length == 0)
        {
            waves = new M10Wave[]
            {
                new M10Wave(10f, 2, 3.1f),
                new M10Wave(38f, 3, 3.7f),
                new M10Wave(72f, 4, 4.4f)
            };
        }

        TryResolveGates();
    }

    private bool TryResolveGates()
    {
        Map10NavMeshBuilder.EnsureBuilt();
        if (!Map10NavMeshBuilder.IsBuilt) return false;

        if (gates != null && gates.Length > 0)
        {
            List<Vector3> list = new List<Vector3>(gates.Length);
            foreach (Transform g in gates)
            {
                if (g != null) list.Add(g.position);
            }
            if (list.Count > 0)
            {
                resolvedGatePositions = list.ToArray();
                return true;
            }
        }

        GameObject player = GameObject.FindWithTag("Player");
        Vector3 avoidPos = player != null ? player.transform.position : new Vector3(3f, 0.5f, -3f);
        resolvedGatePositions = Map10NavMeshBuilder.GetFarSpawnGates(avoidPos, 3, 18f);

        Transform gatesParent = transform.Find("Gates");
        if (gatesParent == null)
        {
            GameObject gp = new GameObject("Gates");
            gp.transform.SetParent(transform);
            gatesParent = gp.transform;
        }
        else
        {
            for (int i = gatesParent.childCount - 1; i >= 0; i--)
                Destroy(gatesParent.GetChild(i).gameObject);
        }

        for (int i = 0; i < resolvedGatePositions.Length; i++)
        {
            GameObject g = new GameObject($"Gate_{i + 1}");
            g.transform.SetParent(gatesParent);
            g.transform.position = resolvedGatePositions[i];
        }
        return resolvedGatePositions != null && resolvedGatePositions.Length > 0;
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        if (M10Round.Stopped || Time.timeScale <= 0f || Map10Finish.IsLevelFinished) return;

        if (bannerTimer > 0f) bannerTimer -= Time.deltaTime;

        roundClock += Time.deltaTime;
        if (waves == null || nextWaveIndex >= waves.Length) return;

        if (roundClock >= waves[nextWaveIndex].startTime)
        {
            SpawnWave(waves[nextWaveIndex], nextWaveIndex + 1, waves.Length);
            nextWaveIndex++;
        }
    }

    private void SpawnWave(M10Wave wave, int waveNum, int total)
    {
        if (resolvedGatePositions == null || resolvedGatePositions.Length == 0)
        {
            TryResolveGates();
        }
        if (resolvedGatePositions == null || resolvedGatePositions.Length == 0) return;

        GameObject modelPrefab = ResolveMonsterModelPrefab();

        for (int i = 0; i < wave.count; i++)
        {
            Vector3 gatePos = resolvedGatePositions[i % resolvedGatePositions.Length];
            if (NavMesh.SamplePosition(gatePos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                gatePos = hit.position;
            }

            GameObject enemyObj = new GameObject($"Wave{waveNum}_Demon_{i + 1}");
            enemyObj.transform.position = gatePos;
            enemyObj.transform.rotation = Quaternion.identity;

            Map10Enemy enemy = enemyObj.AddComponent<Map10Enemy>();
            if (modelPrefab != null)
            {
                enemy.SetMonsterModelPrefab(modelPrefab, true);
            }

            if (patrolPoints != null && patrolPoints.Length > 0)
            {
                enemy.Setup(patrolPoints, wave.speed);
            }
            else
            {
                Vector3[] autoPatrol = Map10NavMeshBuilder.GetPatrolPointsNear(gatePos, 4);
                enemy.Setup(autoPatrol, wave.speed);
            }
        }

        bannerMessage = $"⚠️ DALGA {waveNum}/{total} GELDİ! ({wave.count} Canavar · Hız {wave.speed:0.0})";
        bannerTimer = 3.2f;

        M10AudioManager.EnsureInstance().PlayWaveWarning();
        Debug.Log($"[M10WaveSpawner] {bannerMessage}");
    }

    private GameObject ResolveMonsterModelPrefab()
    {
        if (monsterPrefabOverride != null) return monsterPrefabOverride;

        Map10EnemyManager mgr = FindFirstObjectByType<Map10EnemyManager>();
        if (mgr != null && mgr.MonsterModelPrefab != null)
        {
            monsterPrefabOverride = mgr.MonsterModelPrefab;
            return monsterPrefabOverride;
        }

#if UNITY_EDITOR
        monsterPrefabOverride = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Project/Art/Prefabs/Map10_Ygt/M10_MonsterModel.prefab"
        );
#endif
        return monsterPrefabOverride;
    }

    private void EnsureTextures()
    {
        if (pillBgTex == null)
        {
            pillBgTex = new Texture2D(1, 1);
            pillBgTex.SetPixel(0, 0, new Color(0.08f, 0.06f, 0.1f, 0.86f));
            pillBgTex.Apply();
        }
        if (accentTex == null)
        {
            accentTex = new Texture2D(1, 1);
            accentTex.SetPixel(0, 0, new Color(0.95f, 0.35f, 0.12f, 1f));
            accentTex.Apply();
        }
        if (bannerBgTex == null)
        {
            bannerBgTex = new Texture2D(1, 1);
            bannerBgTex.SetPixel(0, 0, new Color(0.28f, 0.04f, 0.04f, 0.9f));
            bannerBgTex.Apply();
        }
    }

    void OnGUI()
    {
        if (!Application.isPlaying || M10Round.Stopped || Map10Finish.IsLevelFinished) return;

        // Sağ üstte Ses [Tab] butonunun hemen solunda köşeleri kesik kanlı Dalga göstergesi
        float pillW = 200f;
        float pillH = 40f;
        float pillX = Screen.width - 134f - 20f - pillW - 10f;
        float pillY = 20f;

        Texture2D pillTex = M10HudStyle.GetChamferedPanel(
            "wave_pill", 200, 40, 12,
            new Color(0.14f, 0.03f, 0.05f, 0.90f),
            new Color(0.05f, 0.02f, 0.03f, 0.95f),
            new Color(0.85f, 0.16f, 0.14f, 0.96f),
            new Color(1f, 0.28f, 0.12f, 1f),
            true, true
        );
        GUI.DrawTexture(new Rect(pillX, pillY, pillW, pillH), pillTex);

        GUIStyle pillStyle = new GUIStyle(GUI.skin.label);
        pillStyle.fontSize = 13;
        pillStyle.fontStyle = FontStyle.Bold;
        pillStyle.alignment = TextAnchor.MiddleCenter;
        pillStyle.normal.textColor = new Color(1f, 0.85f, 0.45f);

        string label;
        if (waves != null && nextWaveIndex < waves.Length)
        {
            int rem = Mathf.CeilToInt(Mathf.Max(0f, waves[nextWaveIndex].startTime - roundClock));
            label = $"DALGA {nextWaveIndex}/{waves.Length}  ({rem}s)";
        }
        else
        {
            label = $"DALGA {TotalWaves}/{TotalWaves} (SON)";
        }

        GUI.Label(new Rect(pillX + 6f, pillY, pillW - 8f, pillH), label, pillStyle);

        // Yeni dalga geldiğinde üst-ortada kanlı korku uyarı şeridi
        if (bannerTimer > 0f && !string.IsNullOrEmpty(bannerMessage))
        {
            float alpha = Mathf.Clamp01(bannerTimer < 0.6f ? bannerTimer / 0.6f : 1f);
            float bw = 470f;
            float bh = 46f;
            float bx = (Screen.width - bw) / 2f;
            float by = 104f;

            Texture2D bannerTex = M10HudStyle.GetChamferedPanel(
                "wave_banner", 470, 46, 14,
                new Color(0.32f, 0.03f, 0.04f, 0.94f),
                new Color(0.10f, 0.01f, 0.02f, 0.96f),
                new Color(1f, 0.22f, 0.16f, 1f),
                new Color(1f, 0.55f, 0.14f, 1f),
                false, true
            );

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(bx, by, bw, bh), bannerTex);

            GUIStyle bannerStyle = new GUIStyle(GUI.skin.label);
            bannerStyle.fontSize = 15;
            bannerStyle.fontStyle = FontStyle.Bold;
            bannerStyle.alignment = TextAnchor.MiddleCenter;
            bannerStyle.normal.textColor = new Color(1f, 0.9f, 0.48f, alpha);
            GUI.Label(new Rect(bx, by, bw, bh), bannerMessage, bannerStyle);
            GUI.color = prev;
        }
    }
}
