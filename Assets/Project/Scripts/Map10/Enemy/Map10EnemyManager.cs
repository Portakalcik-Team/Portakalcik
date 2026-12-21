using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class Map10EnemyManager : MonoBehaviour
{
    [Header("Özel 3D Canavar Modeli")]
    [SerializeField] private GameObject monsterModelPrefab;

    [Header("Başlangıç Nöbetçi Limiti (Dalgalar Dışında)")]
    [SerializeField] private int maxInitialGuards = 6;

    private const string MonsterPrefabAssetPath = "Assets/Project/Art/Prefabs/Map10_Ygt/M10_MonsterModel.prefab";

    private static bool initialGuardsTrimmed = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        initialGuardsTrimmed = false;
    }

    public GameObject MonsterModelPrefab => monsterModelPrefab;

    public void SetMonsterModelPrefab(GameObject prefab)
    {
        monsterModelPrefab = prefab;
    }

    private static GameObject ResolveMonsterModelPrefab()
    {
        Map10EnemyManager mgr = FindAnyObjectByType<Map10EnemyManager>();
        if (mgr != null && mgr.monsterModelPrefab != null)
            return mgr.monsterModelPrefab;

#if UNITY_EDITOR
        GameObject editorPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(MonsterPrefabAssetPath);
        if (editorPrefab != null)
        {
            if (mgr != null) mgr.monsterModelPrefab = editorPrefab;
            return editorPrefab;
        }
#endif
        return null;
    }

    private static bool IsInsideEnemyVisualHierarchy(Transform t)
    {
        Transform cur = t;
        while (cur != null)
        {
            string n = cur.name;
            if (n == "EnemyVisuals" || n == "CustomMonsterModel" || n == "ScalePivot" || n == "MeshRoot")
                return true;
            cur = cur.parent;
        }
        return false;
    }

    void OnEnable()
    {
        EnsureMap();
        AttachEnemies();
    }

    void Start()
    {
        if (Application.isPlaying)
        {
            initialGuardsTrimmed = false;
            StartCoroutine(SetupEnemiesDelayed());
            return;
        }

        EnsureMap();
        AttachEnemies();
    }

    private void EnsureMap()
    {
        Map10TreeManager.EnsureMap();
    }

    private IEnumerator SetupEnemiesDelayed()
    {
        // MapGenerator'ın haritayı ve düşmanları üretmesini bekle
        yield return null;

        Map10NavMeshBuilder.EnsureBuilt(true);
        AttachEnemies();
        TrimExcessInitialGuards();
        M10WaveSpawner.EnsureInstance();

        yield return new WaitForSeconds(0.4f);
        Map10NavMeshBuilder.EnsureBuilt(false);
        AttachEnemies();
    }

    private void TrimExcessInitialGuards()
    {
        if (!Application.isPlaying || initialGuardsTrimmed) return;

        Map10Enemy[] all = FindObjectsByType<Map10Enemy>(FindObjectsSortMode.None);
        if (all == null || all.Length <= maxInitialGuards)
        {
            initialGuardsTrimmed = true;
            return;
        }

        GameObject player = GameObject.FindWithTag("Player");
        Vector3 spawnPos = player != null ? player.transform.position : new Vector3(3f, 0.5f, -3f);

        // Başlangıç bölgesinden en az 10m uzaktakileri seç ve haritaya eşit yay
        List<Map10Enemy> candidates = new List<Map10Enemy>();
        List<Map10Enemy> tooClose = new List<Map10Enemy>();

        foreach (Map10Enemy e in all)
        {
            if (e == null || e.name.StartsWith("Wave")) continue;
            if (Vector3.Distance(e.transform.position, spawnPos) < 10f)
                tooClose.Add(e);
            else
                candidates.Add(e);
        }

        foreach (Map10Enemy close in tooClose)
        {
            if (close != null) Destroy(close.gameObject);
        }

        if (candidates.Count > maxInitialGuards)
        {
            candidates.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z));
            HashSet<Map10Enemy> keep = new HashSet<Map10Enemy>();
            for (int k = 0; k < maxInitialGuards; k++)
            {
                int idx = Mathf.Clamp(Mathf.RoundToInt((k + 0.5f) / maxInitialGuards * (candidates.Count - 1)), 0, candidates.Count - 1);
                keep.Add(candidates[idx]);
            }

            foreach (Map10Enemy c in candidates)
            {
                if (c != null && !keep.Contains(c))
                {
                    Destroy(c.gameObject);
                }
            }
        }

        initialGuardsTrimmed = true;
        Debug.Log($"[Map10EnemyManager] Başlangıçta {maxInitialGuards} nöbetçi bırakıldı; devamı 3 dalga halinde gelecek!");
    }

    public static void AttachEnemies()
    {
        GameObject modelPrefab = ResolveMonsterModelPrefab();
        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);

        foreach (GameObject obj in allObjects)
        {
            if (obj == null) continue;
            if (IsInsideEnemyVisualHierarchy(obj.transform)) continue;

            string name = obj.name.ToLower();

            // Manager veya player objelerini kesinlikle atla
            if (name.Contains("manager") || name.Contains("player") || name.Contains("generator"))
                continue;

            // Canavar adlandırmalarına uyuyor mu?
            bool isEnemy = name.Contains("dikenbocegi") ||
                           name.Contains("diken") ||
                           name.Contains("golgeyarasa") ||
                           name.Contains("ormantilkisi") ||
                           name.Contains("kokgolemi") ||
                           name.Contains("labirentmuhafiz") ||
                           name.Contains("hazard");

            // Eğer GeneratedMap altındaki Enemies klasöründeyse
            if (obj.transform.parent != null && obj.transform.parent.name.ToLower().Contains("enemies"))
            {
                isEnemy = true;
            }

            // Path veya zemin objeleri hariç
            if (name.StartsWith("path_"))
            {
                isEnemy = false;
            }

            if (isEnemy)
            {
                Map10Enemy enemy = obj.GetComponent<Map10Enemy>();
                if (enemy == null)
                {
                    enemy = obj.AddComponent<Map10Enemy>();
                }

                if (modelPrefab != null)
                {
                    enemy.SetMonsterModelPrefab(modelPrefab);
                }
                else
                {
                    enemy.SetupEnemyVisuals();
                }
            }
        }
    }
}
