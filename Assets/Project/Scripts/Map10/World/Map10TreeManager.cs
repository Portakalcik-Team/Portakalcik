using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class Map10TreeManager : MonoBehaviour
{
    private static string lastSyncedMapText = "";

    [Header("Ağaç Salınım Controller ve Materyaller")]
    [SerializeField] private RuntimeAnimatorController treeSwayController;
    [SerializeField] private GameObject treeModelPrefab;
    [SerializeField] private Material treeTrunkMaterial;
    [SerializeField] private Material treeLeavesMaterial;
    [SerializeField] private Material treeFruitMaterial;

    public void SetTreeModelPrefab(GameObject prefab)
    {
        if (prefab != null) treeModelPrefab = prefab;
    }

    void Awake()
    {
        Transform tv = transform.Find("TreeVisuals");
        if (tv != null)
        {
            if (Application.isPlaying) Destroy(tv.gameObject);
            else DestroyImmediate(tv.gameObject);
        }
        Map10Tree t = GetComponent<Map10Tree>();
        if (t != null)
        {
            if (Application.isPlaying) Destroy(t);
            else DestroyImmediate(t);
        }
    }

    void OnEnable()
    {
        EnsureMap();
        AttachTrees();
    }

    void Start()
    {
        EnsureMap();
        AttachTrees();
        if (Application.isPlaying)
        {
            StartCoroutine(SetupTreesDelayed());
        }
    }

    void Update()
    {
        // Edit modunda harita güncel değilse anında oluştur
        if (!Application.isPlaying)
        {
            MapGenerator gen = FindFirstObjectByType<MapGenerator>();
            if (gen != null && gen.mapText != lastSyncedMapText)
            {
                EnsureMap(true);
            }
        }
    }

    [ContextMenu("Haritayı Yeniden Üret (Force Generate)")]
    public void ForceRegenerate()
    {
        EnsureMap(true);
    }

    public static void EnsureMap(bool force = false)
    {
        MapGenerator gen = FindFirstObjectByType<MapGenerator>();
        if (gen == null || string.IsNullOrEmpty(gen.mapText)) return;

        GameObject genMap = GameObject.Find("GeneratedMap");
        Transform walls = genMap != null ? genMap.transform.Find("Walls") : null;
        int wallCount = walls != null ? walls.childCount : 0;

        int expectedWalls = 0;
        for (int i = 0; i < gen.mapText.Length; i++)
        {
            if (gen.mapText[i] == '█') expectedWalls++;
        }

        bool mapExists = genMap != null && wallCount >= 200 && (expectedWalls == 0 || wallCount == expectedWalls);
        bool textChanged = !string.IsNullOrEmpty(lastSyncedMapText) && lastSyncedMapText != gen.mapText;
        bool needsRegen = force || !mapExists || textChanged;

        if (!needsRegen)
        {
            lastSyncedMapText = gen.mapText;
            return;
        }

        if (needsRegen)
        {
            // Eski GeneratedMap objesini sahneden kaldır
            if (genMap != null)
            {
                if (Application.isPlaying) Destroy(genMap);
                else DestroyImmediate(genMap);
            }

            gen.GenerateMap();
            lastSyncedMapText = gen.mapText;

            // Ağaçları ve canavarları dönüştür
            AttachTrees();
            Map10EnemyManager.AttachEnemies();

            Debug.Log($"[Map10TreeManager] ✅ Güncel 21x21 harita başarıyla sahneye yerleştirildi! Duvar: {wallCount}");
        }
    }

    private IEnumerator SetupTreesDelayed()
    {
        yield return null;
        AttachTrees();

        yield return new WaitForSeconds(0.5f);
        AttachTrees();
    }

    private static RuntimeAnimatorController ResolveTreeSwayController()
    {
        Map10TreeManager mgr = FindFirstObjectByType<Map10TreeManager>();
        if (mgr != null && mgr.treeSwayController != null)
        {
            return mgr.treeSwayController;
        }

#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Project/Art/M10_Anim/M10_Agac.controller"
        );
#else
        return null;
#endif
    }

    private static GameObject ResolveTreeModelPrefab(Map10TreeManager mgr)
    {
        if (mgr != null && mgr.treeModelPrefab != null)
        {
            return mgr.treeModelPrefab;
        }

#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Project/Art/Prefabs/Map10_Ygt/M10_MandarinTreeModel.prefab"
        );
#else
        return null;
#endif
    }

    public static void AttachTrees()
    {
        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        RuntimeAnimatorController swayCtrl = ResolveTreeSwayController();
        Map10TreeManager mgr = FindFirstObjectByType<Map10TreeManager>();
        GameObject modelPrefab = ResolveTreeModelPrefab(mgr);
        Material trunkMat = mgr != null ? mgr.treeTrunkMaterial : null;
        Material leavesMat = mgr != null ? mgr.treeLeavesMaterial : null;
        Material fruitMat = mgr != null ? mgr.treeFruitMaterial : null;

#if UNITY_EDITOR
        if (trunkMat == null)
        {
            trunkMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Project/Art/Ygt_Materials/Agaclar1.mat"
            );
        }
#endif

        foreach (GameObject obj in allObjects)
        {
            if (obj == null) continue;

            string name = obj.name.ToLower();

            // Görsel alt parçalarına veya 'Trees' konteynerine yanlışlıkla eklenmiş Map10Tree varsa temizle
            if (name == "trees" || name == "treevisuals" || name == "salinim" || name == "trunk" ||
                name == "customtreemodel" || name == "fruitcontainer" || name == "meshroot" ||
                name == "scalepivot" || name == "leaf" ||
                name.StartsWith("tree_small") || name.StartsWith("leaves_") || name.StartsWith("mandarin_"))
            {
                Map10Tree stray = obj.GetComponent<Map10Tree>();
                if (stray != null)
                {
                    if (Application.isPlaying) Destroy(stray);
                    else DestroyImmediate(stray);
                }
                if (name == "trees")
                {
                    Transform straySal = obj.transform.Find("Salinim");
                    if (straySal != null)
                    {
                        if (Application.isPlaying) Destroy(straySal.gameObject);
                        else DestroyImmediate(straySal.gameObject);
                    }
                    Transform strayVis = obj.transform.Find("TreeVisuals");
                    if (strayVis != null)
                    {
                        if (Application.isPlaying) Destroy(strayVis.gameObject);
                        else DestroyImmediate(strayVis.gameObject);
                    }
                }
                continue;
            }

            // Bir ağacın görsel alt parçalarını (Salinim / TreeVisuals / FBX alt objeleri) asla ayrı ağaç yapma
            Transform p = obj.transform.parent;
            bool insideTreeVisual = false;
            while (p != null)
            {
                string pn = p.name.ToLower();
                if (pn == "treevisuals" || pn == "salinim" || pn == "customtreemodel" ||
                    pn == "scalepivot" || pn == "meshroot" || pn == "fruitcontainer")
                {
                    insideTreeVisual = true;
                    break;
                }
                p = p.parent;
            }
            if (insideTreeVisual)
            {
                continue;
            }

            // Manager, player veya spawner pad objelerini kesinlikle atla
            if (name.Contains("manager") || name.Contains("player") || name.Contains("generator") || name.Contains("pad"))
                continue;

            // Ağaç adlandırmalarına uyuyor mu?
            bool isTree = name.Contains("mandalina") ||
                          name.Contains("tree") ||
                          name.Contains("portakal") ||
                          name.Contains("limon") ||
                          obj.GetComponent("FruitTree") != null;

            // Eğer GeneratedMap altındaki Trees klasöründeyse veya ağaçsa
            if (obj.transform.parent != null && obj.transform.parent.name.ToLower().Contains("trees"))
            {
                isTree = true;
            }

            // Path veya zemin objeleri hariç
            if (name.StartsWith("path_"))
            {
                isTree = false;
            }

            if (isTree)
            {
                Map10Tree tree = obj.GetComponent<Map10Tree>();
                if (tree == null)
                {
                    tree = obj.AddComponent<Map10Tree>();
                }
                if (tree != null && modelPrefab != null)
                {
                    tree.SetTreeModelPrefab(modelPrefab);
                }
                if (tree != null && swayCtrl != null)
                {
                    tree.SetSwayController(swayCtrl);
                }
                if (tree != null)
                {
                    tree.SetMaterials(trunkMat, leavesMat, fruitMat);
                }
            }
        }
    }
}
