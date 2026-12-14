using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[ExecuteAlways]
public class Map10Tree : MonoBehaviour
{
    private static readonly List<Map10Tree> allTrees = new List<Map10Tree>();

    [Header("Ağaç Meyve Ayarları")]
    [SerializeField] private int maxFruits = 5;
    [SerializeField] private float interactDistance = 3.2f;
    [SerializeField] private float fruitRespawnDelay = 5f;

    [Header("Özel 3D Ağaç Modeli")]
    [SerializeField] private GameObject customTreePrefab;

    [Header("Görsel Renkler ve Özel Materyaller")]
    [SerializeField] private Color trunkColor = new Color(0.42f, 0.25f, 0.12f); // Ağaç kabuğu kahverengisi
    [SerializeField] private Color leavesColor = new Color(0.18f, 0.65f, 0.22f); // Taze yaprak yeşili
    [SerializeField] private Color fruitColor = new Color(1f, 0.52f, 0.05f);   // Olgun mandalina turuncusu
    [SerializeField] private Material customTrunkMaterial;
    [SerializeField] private Material customLeavesMaterial;
    [SerializeField] private Material customFruitMaterial;

    [Header("Salınım Animasyonu")]
    [SerializeField] private RuntimeAnimatorController swayController;

    private int currentFruits;
    private readonly List<GameObject> fruitObjects = new List<GameObject>();
    private readonly List<float> pendingRespawns = new List<float>();
    private Transform fruitContainer;
    private Transform playerTransform;
    private Map10PlayerCarry playerCarry;
    private InputAction interactAction;
    private bool isPlayerNear = false;
    private Transform salinimTransform;

    private static readonly Vector3[] RealTreeFruitOffsets = new Vector3[]
    {
        new Vector3(0.68f, 1.95f, 0.52f),
        new Vector3(-0.72f, 2.05f, 0.48f),
        new Vector3(0.58f, 2.35f, -0.68f),
        new Vector3(-0.62f, 2.25f, -0.56f),
        new Vector3(0.12f, 2.65f, 0.78f),
        new Vector3(-0.15f, 1.78f, -0.74f),
    };

    public static bool IsPlayerNearAnyTree(Vector3 playerPos, float radius)
    {
        for (int i = 0; i < allTrees.Count; i++)
        {
            if (allTrees[i] != null && Vector3.Distance(allTrees[i].transform.position, playerPos) <= radius)
            {
                return true;
            }
        }
        return false;
    }

    void OnEnable()
    {
        if (!allTrees.Contains(this)) allTrees.Add(this);
        SetupTree();
    }

    void OnDisable()
    {
        allTrees.Remove(this);
    }

    void Start()
    {
        SetupTree();

        if (Application.isPlaying)
        {
            // Player'ı bul
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
                playerCarry = player.GetComponent<Map10PlayerCarry>();
                if (playerCarry == null)
                {
                    playerCarry = player.AddComponent<Map10PlayerCarry>();
                }
            }

            if (InputSystem.actions != null)
            {
                interactAction = InputSystem.actions.FindAction("Interact");
            }
        }
    }

    public void SetSwayController(RuntimeAnimatorController controller)
    {
        if (controller == null) return;
        swayController = controller;
        EnsureSalinimAnimator();
    }

    public void SetTreeModelPrefab(GameObject prefab, bool forceRebuild = false)
    {
        if (prefab == null) return;
        customTreePrefab = prefab;

        if (salinimTransform == null)
        {
            SetupTree();
            return;
        }

        Transform existingVisuals = salinimTransform.Find("TreeVisuals");
        if (forceRebuild || existingVisuals == null || existingVisuals.Find("CustomTreeModel") == null)
        {
            if (existingVisuals != null)
            {
                if (Application.isPlaying) Destroy(existingVisuals.gameObject);
                else DestroyImmediate(existingVisuals.gameObject);
            }
            SetupTree();
        }
    }

    private GameObject ResolveCustomTreePrefab()
    {
        if (customTreePrefab != null) return customTreePrefab;

#if UNITY_EDITOR
        customTreePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Project/Art/Prefabs/Map10_Ygt/M10_MandarinTreeModel.prefab"
        );
#endif
        return customTreePrefab;
    }

    public void SetMaterials(Material trunkMat, Material leavesMat, Material fruitMat)
    {
        if (trunkMat != null) customTrunkMaterial = trunkMat;
        if (leavesMat != null) customLeavesMaterial = leavesMat;
        if (fruitMat != null) customFruitMaterial = fruitMat;

        Transform vr = transform.Find("Salinim/TreeVisuals");
        if (vr == null) vr = transform.Find("TreeVisuals");
        if (vr != null) ApplyCustomMaterials(vr);
    }

    private Material ResolveTrunkMaterial(Shader fallbackShader)
    {
        if (customTrunkMaterial != null) return customTrunkMaterial;

        // Kök prefab üzerinde kullanıcının atadığı materyal varsa (ör. Agaclar1 / jolcham) onu koru
        MeshRenderer baseRend = GetComponent<MeshRenderer>();
        if (baseRend != null && baseRend.sharedMaterial != null)
        {
            customTrunkMaterial = baseRend.sharedMaterial;
            return customTrunkMaterial;
        }

#if UNITY_EDITOR
        customTrunkMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Project/Art/Ygt_Materials/Agaclar1.mat"
        );
        if (customTrunkMaterial != null) return customTrunkMaterial;
#endif
        return new Material(fallbackShader) { color = trunkColor };
    }

    private void ApplyCustomMaterials(Transform visualRoot)
    {
        bool hasRealModel = visualRoot.Find("CustomTreeModel") != null;

        if (!hasRealModel)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material trunkMat = ResolveTrunkMaterial(shader);
            Transform trunkTr = visualRoot.Find("Trunk");
            if (trunkTr != null && trunkMat != null)
            {
                Renderer r = trunkTr.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = trunkMat;
            }

            if (customLeavesMaterial != null)
            {
                Transform lMain = visualRoot.Find("Leaves_Main");
                if (lMain != null && lMain.GetComponent<Renderer>() != null)
                    lMain.GetComponent<Renderer>().sharedMaterial = customLeavesMaterial;

                Transform lTop = visualRoot.Find("Leaves_Top");
                if (lTop != null && lTop.GetComponent<Renderer>() != null)
                    lTop.GetComponent<Renderer>().sharedMaterial = customLeavesMaterial;
            }
        }

        if (customFruitMaterial != null)
        {
            Transform searchRoot = visualRoot.Find("FruitContainer");
            if (searchRoot == null) searchRoot = visualRoot;

            for (int i = 0; i < searchRoot.childCount; i++)
            {
                Transform c = searchRoot.GetChild(i);
                if (c.name.StartsWith("Mandarin_") && c.GetComponent<Renderer>() != null)
                {
                    c.GetComponent<Renderer>().sharedMaterial = customFruitMaterial;
                }
            }
        }
    }

    private RuntimeAnimatorController ResolveSwayController()
    {
        if (swayController != null) return swayController;

#if UNITY_EDITOR
        swayController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Project/Art/M10_Anim/M10_Agac.controller"
        );
#endif
        return swayController;
    }

    private float GetBasePivotLocalY()
    {
        float scaleY = Mathf.Abs(transform.localScale.y);
        if (scaleY < 0.01f) scaleY = 1f;
        return -0.45f / scaleY;
    }

    private static Material cachedFruitMat;
    private static Material cachedLeafMat;
    private static GUIStyle cachedNearStyle;
    private static GUIStyle cachedEmptyStyle;

    private void EnsureSalinimAnimator()
    {
        if (salinimTransform == null)
        {
            salinimTransform = transform.Find("Salinim");
        }
        if (salinimTransform == null) return;

        Animator anim = salinimTransform.GetComponent<Animator>();
        if (anim == null)
        {
            anim = salinimTransform.gameObject.AddComponent<Animator>();
        }
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullCompletely;

        RuntimeAnimatorController ctrl = ResolveSwayController();
        if (ctrl != null && anim.runtimeAnimatorController != ctrl)
        {
            anim.runtimeAnimatorController = ctrl;
        }

        M10SwayStart sway = salinimTransform.GetComponent<M10SwayStart>();
        if (sway == null)
        {
            sway = salinimTransform.gameObject.AddComponent<M10SwayStart>();
        }
        sway.Configure(anim, "Agac_Sallan", 0.8f, 1.2f);
    }

    private void SetupTree()
    {
        // Alt görsel objelerinden biri veya 'Trees' konteyneri ise kesinlikle ağaç olarak kurma
        string lowerName = gameObject.name.ToLower();
        if (lowerName == "trees" || lowerName == "treevisuals" || lowerName == "salinim")
            return;

        // Limon/Portakal prefablarında kalan eski PlayerTrigger ağacı dokununca silmesin
        MonoBehaviour legacyTrigger = GetComponent("PlayerTrigger") as MonoBehaviour;
        if (legacyTrigger != null)
        {
            legacyTrigger.enabled = false;
        }

        currentFruits = maxFruits;

        // Orijinal küp MeshRenderer'ını gizle (collider kalsın)
        MeshRenderer baseRend = GetComponent<MeshRenderer>();
        if (baseRend != null)
        {
            baseRend.enabled = false;
        }

        float baseLocalY = GetBasePivotLocalY();

        // Salinim (taban pivotlu boş animasyon objesi) oluştur veya bul
        salinimTransform = transform.Find("Salinim");
        if (salinimTransform == null)
        {
            GameObject salinimObj = new GameObject("Salinim");
            salinimTransform = salinimObj.transform;
            salinimTransform.SetParent(transform);
            salinimTransform.localRotation = Quaternion.identity;
            salinimTransform.localScale = Vector3.one;
        }
        salinimTransform.localPosition = new Vector3(0f, baseLocalY, 0f);

        // Zaten Salinim altında veya kökte TreeVisuals varsa kullan (ama eski küre/silindir ağaçsa yeni modele yükselt)
        GameObject realPrefab = ResolveCustomTreePrefab();
        Transform existingUnderSalinim = salinimTransform.Find("TreeVisuals");
        Transform existingUnderRoot = transform.Find("TreeVisuals");

        if (existingUnderSalinim != null)
        {
            if (realPrefab != null && existingUnderSalinim.Find("CustomTreeModel") == null)
            {
                if (Application.isPlaying) Destroy(existingUnderSalinim.gameObject);
                else DestroyImmediate(existingUnderSalinim.gameObject);
            }
            else
            {
                existingUnderSalinim.localPosition = new Vector3(0f, -baseLocalY, 0f);
                ApplyCustomMaterials(existingUnderSalinim);
                RefreshFruitObjects(existingUnderSalinim);
                EnsureSalinimAnimator();
                return;
            }
        }

        if (existingUnderRoot != null)
        {
            if (realPrefab != null && existingUnderRoot.Find("CustomTreeModel") == null)
            {
                if (Application.isPlaying) Destroy(existingUnderRoot.gameObject);
                else DestroyImmediate(existingUnderRoot.gameObject);
            }
            else
            {
                existingUnderRoot.SetParent(salinimTransform, false);
                existingUnderRoot.localPosition = new Vector3(0f, -baseLocalY, 0f);
                existingUnderRoot.localRotation = Quaternion.identity;
                existingUnderRoot.localScale = Vector3.one;
                ApplyCustomMaterials(existingUnderRoot);
                RefreshFruitObjects(existingUnderRoot);
                EnsureSalinimAnimator();
                return;
            }
        }

        // Ağaç görselini Salinim altına oluştur
        BuildTreeVisuals(salinimTransform, -baseLocalY);
        EnsureSalinimAnimator();
    }

    private void RefreshFruitObjects(Transform visualRoot)
    {
        fruitObjects.Clear();
        fruitContainer = visualRoot.Find("FruitContainer");
        Transform searchRoot = fruitContainer != null ? fruitContainer : visualRoot;

        for (int i = 0; i < searchRoot.childCount; i++)
        {
            Transform child = searchRoot.GetChild(i);
            if (child.name.StartsWith("Mandarin_"))
            {
                fruitObjects.Add(child.gameObject);
            }
        }
        currentFruits = fruitObjects.Count;
    }

    private Material BuildFruitMaterial(Shader shader)
    {
        if (customFruitMaterial != null) return customFruitMaterial;

        if (cachedFruitMat == null)
        {
            cachedFruitMat = new Material(shader) { color = new Color(1f, 0.48f, 0.02f) };
            cachedFruitMat.EnableKeyword("_EMISSION");
            cachedFruitMat.SetColor("_EmissionColor", new Color(0.32f, 0.12f, 0f));
        }
        return cachedFruitMat;
    }

    private Material BuildLeafAccentMaterial(Shader shader)
    {
        if (cachedLeafMat == null)
        {
            cachedLeafMat = new Material(shader) { color = new Color(0.16f, 0.68f, 0.2f) };
        }
        return cachedLeafMat;
    }

    private GameObject CreateMandarinVisual(int index, Vector3 pos, Transform parent, Material fruitMat, Material leafMat, float scaleMult)
    {
        GameObject fruit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fruit.name = $"Mandarin_{index}";
        fruit.transform.SetParent(parent);
        fruit.transform.localPosition = pos;
        fruit.transform.localScale = new Vector3(0.23f, 0.19f, 0.23f) * scaleMult;
        DestroyCollider(fruit);
        Renderer fr = fruit.GetComponent<Renderer>();
        fr.sharedMaterial = fruitMat;
        fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaf.name = "Leaf";
        leaf.transform.SetParent(fruit.transform);
        leaf.transform.localPosition = new Vector3(0.12f, 0.52f, 0f);
        leaf.transform.localScale = new Vector3(0.4f, 0.18f, 0.24f);
        leaf.transform.localRotation = Quaternion.Euler(15f, 25f, 15f);
        DestroyCollider(leaf);
        Renderer lr = leaf.GetComponent<Renderer>();
        lr.sharedMaterial = leafMat;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return fruit;
    }

    /// <summary>
    /// Ağaç gövdesi, yaprak tacı ve toplanabilir turuncu mandalinaları oluşturur
    /// </summary>
    private void BuildTreeVisuals(Transform parentRoot, float visualOffsetY)
    {
        Transform visualRoot = new GameObject("TreeVisuals").transform;
        visualRoot.SetParent(parentRoot);
        visualRoot.localPosition = new Vector3(0f, visualOffsetY, 0f);
        visualRoot.localRotation = Quaternion.identity;
        visualRoot.localScale = Vector3.one;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material fruitMat = BuildFruitMaterial(shader);
        Material leafAccentMat = BuildLeafAccentMaterial(shader);

        GameObject realPrefab = ResolveCustomTreePrefab();
        if (realPrefab != null)
        {
            float sx = Mathf.Max(0.1f, Mathf.Abs(transform.localScale.x));
            float sy = Mathf.Max(0.1f, Mathf.Abs(transform.localScale.y));
            float sz = Mathf.Max(0.1f, Mathf.Abs(transform.localScale.z));
            Vector3 invScale = new Vector3(1f / sx, 1f / sy, 1f / sz);
            float floorLocalY = -visualOffsetY; // Salinim'in zemin taban hizasına (y=0.05) indir

            GameObject modelInstance = Instantiate(realPrefab, visualRoot);
            modelInstance.name = "CustomTreeModel";
            modelInstance.transform.localPosition = new Vector3(0f, floorLocalY - (0.03f / sy), 0f);
            modelInstance.transform.localRotation = Quaternion.identity;
            modelInstance.transform.localScale = invScale;

            foreach (Collider col in modelInstance.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            GameObject fcObj = new GameObject("FruitContainer");
            fruitContainer = fcObj.transform;
            fruitContainer.SetParent(visualRoot);
            fruitContainer.localPosition = new Vector3(0f, floorLocalY, 0f);
            fruitContainer.localRotation = Quaternion.identity;
            fruitContainer.localScale = invScale;

            fruitObjects.Clear();
            for (int i = 0; i < maxFruits; i++)
            {
                Vector3 pos = RealTreeFruitOffsets[i % RealTreeFruitOffsets.Length];
                GameObject fruit = CreateMandarinVisual(i, pos, fruitContainer, fruitMat, leafAccentMat, 1f);
                fruitObjects.Add(fruit);
            }
            currentFruits = fruitObjects.Count;
            return;
        }

        fruitContainer = visualRoot;
        Material trunkMat = ResolveTrunkMaterial(shader);
        Material leavesMat = customLeavesMaterial != null ? customLeavesMaterial : new Material(shader) { color = leavesColor };

        // 1. Gövde (Trunk)
        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(visualRoot);
        trunk.transform.localPosition = new Vector3(0f, 0f, 0f);
        trunk.transform.localScale = new Vector3(0.5f, 1.2f, 0.5f);
        DestroyCollider(trunk);
        trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

        // 2. Yaprak Tacı (Canopy - Ana küre ve çevre dolgunluk küreleri)
        GameObject mainCanopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mainCanopy.name = "Leaves_Main";
        mainCanopy.transform.SetParent(visualRoot);
        mainCanopy.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        mainCanopy.transform.localScale = new Vector3(1.7f, 1.4f, 1.7f);
        DestroyCollider(mainCanopy);
        mainCanopy.GetComponent<Renderer>().material = leavesMat;

        // İkincil tepe yaprak küresi (daha organik ağaç hissi)
        GameObject topCanopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        topCanopy.name = "Leaves_Top";
        topCanopy.transform.SetParent(visualRoot);
        topCanopy.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        topCanopy.transform.localScale = new Vector3(1.2f, 1.0f, 1.2f);
        DestroyCollider(topCanopy);
        topCanopy.GetComponent<Renderer>().material = leavesMat;

        // 3. Mandalinalar (Tacın dış yüzeyinde asılı nokta nokta turuncu küreler)
        Vector3[] fruitOffsets = new Vector3[]
        {
            new Vector3(0.65f, 1.2f, 0.45f),
            new Vector3(-0.65f, 1.1f, 0.5f),
            new Vector3(0.55f, 1.4f, -0.6f),
            new Vector3(-0.6f, 1.3f, -0.5f),
            new Vector3(0.1f, 1.6f, 0.75f),
            new Vector3(-0.1f, 1.7f, -0.7f),
        };

        fruitObjects.Clear();
        for (int i = 0; i < maxFruits; i++)
        {
            Vector3 pos = fruitOffsets[i % fruitOffsets.Length];
            GameObject fruit = CreateMandarinVisual(i, pos, visualRoot, fruitMat, leafAccentMat, 1f);
            fruitObjects.Add(fruit);
        }
        currentFruits = fruitObjects.Count;
    }

    private void DestroyCollider(GameObject obj)
    {
        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        // Toplanan mandalinaları 5 saniye sonra ağaçta yeniden çıkar
        for (int i = pendingRespawns.Count - 1; i >= 0; i--)
        {
            pendingRespawns[i] -= Time.deltaTime;
            if (pendingRespawns[i] <= 0f)
            {
                pendingRespawns.RemoveAt(i);
                RespawnSingleMandarin();
            }
        }

        if (playerTransform == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
                playerCarry = player.GetComponent<Map10PlayerCarry>();
            }
            return;
        }

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        isPlayerNear = (dist <= interactDistance);

        // Oyuncu yakındayken E'ye basarsa mandalina topla
        bool ePressed = false;
        if (interactAction != null && interactAction.WasPressedThisFrame())
        {
            ePressed = true;
        }
        else if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            ePressed = true;
        }

        if (isPlayerNear && ePressed)
        {
            HarvestMandarin();
        }
    }

    private void RespawnSingleMandarin()
    {
        if (currentFruits >= maxFruits) return;

        if (fruitContainer == null && salinimTransform != null)
        {
            Transform tv = salinimTransform.Find("TreeVisuals");
            if (tv != null)
            {
                fruitContainer = tv.Find("FruitContainer");
                if (fruitContainer == null) fruitContainer = tv;
            }
        }

        if (fruitContainer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material fruitMat = BuildFruitMaterial(shader);
            Material leafMat = BuildLeafAccentMaterial(shader);

            int slotIdx = fruitObjects.Count;
            Vector3 pos = fruitContainer.name == "FruitContainer"
                ? RealTreeFruitOffsets[slotIdx % RealTreeFruitOffsets.Length]
                : new Vector3(0.6f, 1.3f, 0.5f);

            GameObject newFruit = CreateMandarinVisual(slotIdx, pos, fruitContainer, fruitMat, leafMat, 1f);
            fruitObjects.Add(newFruit);
        }

        currentFruits++;
    }

    private void HarvestMandarin()
    {
        if (currentFruits <= 0)
        {
            Debug.Log("[Map10Tree] Bu ağaçta toplanacak mandalina kalmadı!");
            return;
        }

        currentFruits--;
        pendingRespawns.Add(Mathf.Max(0.5f, fruitRespawnDelay));

        // Ağaçtaki bir meyveyi görsel olarak kaldır
        if (fruitObjects.Count > 0)
        {
            int lastIdx = fruitObjects.Count - 1;
            GameObject f = fruitObjects[lastIdx];
            fruitObjects.RemoveAt(lastIdx);
            if (f != null)
            {
                if (Application.isPlaying) Destroy(f);
                else DestroyImmediate(f);
            }
        }

        // Oyuncunun kemerine ekle ve alma sesini çal
        if (playerCarry != null)
        {
            playerCarry.AddMandarin(1);
        }
        M10AudioManager.EnsureInstance().PlayEquip();
    }

    void OnGUI()
    {
        // Oyuncu ağacın dibindeyken ekranda tatlı bir etkileşim yazısı göster
        if (isPlayerNear && currentFruits > 0)
        {
            if (cachedNearStyle == null)
            {
                cachedNearStyle = new GUIStyle(GUI.skin.box);
                cachedNearStyle.fontSize = 18;
                cachedNearStyle.fontStyle = FontStyle.Bold;
                cachedNearStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);
            }

            string msg = $"[ E ] Mandalina Topla ({currentFruits} adet)";
            float width = 280f;
            float height = 45f;
            float x = (Screen.width - width) / 2f;
            float y = Screen.height - 120f;

            GUI.Box(new Rect(x, y, width, height), msg, cachedNearStyle);
        }
        else if (isPlayerNear && currentFruits <= 0)
        {
            if (cachedEmptyStyle == null)
            {
                cachedEmptyStyle = new GUIStyle(GUI.skin.box);
                cachedEmptyStyle.fontSize = 15;
                cachedEmptyStyle.normal.textColor = Color.gray;
            }

            string msg = "Ağaçta mandalina tükendi";
            float width = 220f;
            float height = 35f;
            float x = (Screen.width - width) / 2f;
            float y = Screen.height - 120f;

            GUI.Box(new Rect(x, y, width, height), msg, cachedEmptyStyle);
        }
    }
}
