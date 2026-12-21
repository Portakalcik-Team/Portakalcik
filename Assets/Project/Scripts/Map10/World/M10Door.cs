using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Map10 çift kanatlı ağır demir kapı sistemi:
/// - Zeminle birebir aynı yükseklikte düz geçiş sağlar (takılma / zıplama gerektirmez).
/// - Koyu taş/demir çerçeve, parmaklıklı çift demir kanat ve kilit ışığı içerir.
/// - Açılınca metal kapı sesiyle her iki kanat yanlara doğru yumuşakça kayar,
///   NavMesh engelini ve çarpışmayı kaldırır.
/// </summary>
public class M10Door : MonoBehaviour
{
    [Header("Kapı Ayarları")]
    [SerializeField] private float openDistance = 3.8f;
    [SerializeField] private float openDuration = 0.65f;
    [SerializeField] private float leafSlideDistance = 1.28f;

    private bool isOpen = false;
    private float openProgress = 0f;
    private Transform player;
    private BoxCollider rootTriggerCol;
    private NavMeshObstacle navObstacle;

    private Transform doorVisuals;
    private Transform leftLeaf;
    private Transform rightLeaf;
    private Collider leftLeafCol;
    private Collider rightLeafCol;
    private Material statusMat;

    private Vector3 leftClosedLocalPos;
    private Vector3 rightClosedLocalPos;

    private static Material sharedFrameMat;
    private static Material sharedSteelMat;
    private static Material sharedDarkBarMat;

    void Start()
    {
        // Zemin bloğu (Path_Door_*) yanlışlıkla M10Door almışsa kendini hemen temizle
        string lower = name.ToLower();
        if (lower.StartsWith("path_") || lower.StartsWith("floor_"))
        {
            Destroy(this);
            return;
        }

        EnsureFlushFloor();
        SetupRootColliderAndNav();
        BuildRealisticIronDoorVisuals();

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
    }

    /// <summary>
    /// Kapının altındaki zemini normal Path zeminleriyle (y=0, üst yüzey 0.05) milimetrik düz tutar.
    /// Önceki 0.2 yükseklikteki blok zeminden 10cm yüksek kalıp takılmaya yol açıyordu.
    /// </summary>
    private void EnsureFlushFloor()
    {
        string pathName = "Path_" + name;
        GameObject existingPath = GameObject.Find(pathName);
        if (existingPath != null)
        {
            M10Door stray = existingPath.GetComponent<M10Door>();
            if (stray != null) Destroy(stray);
            return;
        }

        Transform existingFloor = transform.parent != null ? transform.parent.Find($"Floor_{name}") : null;
        if (existingFloor != null)
        {
            existingFloor.position = new Vector3(transform.position.x, 0f, transform.position.z);
            existingFloor.localScale = new Vector3(3.0f, 0.1f, 3.0f);
            return;
        }

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = $"Floor_{name}";
        if (transform.parent != null) floor.transform.SetParent(transform.parent);
        floor.transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
        floor.transform.localScale = new Vector3(3.0f, 0.1f, 3.0f);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        floor.GetComponent<Renderer>().sharedMaterial = new Material(shader) { color = new Color(0.24f, 0.20f, 0.22f) };
    }

    private void SetupRootColliderAndNav()
    {
        MeshRenderer baseRend = GetComponent<MeshRenderer>();
        if (baseRend != null) baseRend.enabled = false;

        rootTriggerCol = GetComponent<BoxCollider>();
        if (rootTriggerCol == null) rootTriggerCol = gameObject.AddComponent<BoxCollider>();
        rootTriggerCol.isTrigger = true;
        rootTriggerCol.center = Vector3.zero;
        rootTriggerCol.size = new Vector3(1.0f, 1.0f, 2.8f); // Yaklaşma ve mandalina vuruş algılaması

        navObstacle = GetComponent<NavMeshObstacle>();
        if (navObstacle == null) navObstacle = gameObject.AddComponent<NavMeshObstacle>();
        navObstacle.shape = NavMeshObstacleShape.Box;
        navObstacle.center = Vector3.zero;
        navObstacle.size = Vector3.one;
        navObstacle.carving = true;
        navObstacle.carveOnlyStationary = false;
    }

    private static void EnsureSharedMaterials()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (sharedFrameMat == null)
        {
            sharedFrameMat = new Material(shader) { color = new Color(0.16f, 0.15f, 0.17f) };
            sharedFrameMat.SetFloat("_Metallic", 0.35f);
            sharedFrameMat.SetFloat("_Smoothness", 0.3f);
        }
        if (sharedSteelMat == null)
        {
            sharedSteelMat = new Material(shader) { color = new Color(0.26f, 0.28f, 0.31f) };
            sharedSteelMat.SetFloat("_Metallic", 0.78f);
            sharedSteelMat.SetFloat("_Smoothness", 0.52f);
        }
        if (sharedDarkBarMat == null)
        {
            sharedDarkBarMat = new Material(shader) { color = new Color(0.12f, 0.12f, 0.14f) };
            sharedDarkBarMat.SetFloat("_Metallic", 0.85f);
            sharedDarkBarMat.SetFloat("_Smoothness", 0.6f);
        }
    }

    private void BuildRealisticIronDoorVisuals()
    {
        Transform oldVis = transform.Find("DoorVisuals");
        if (oldVis != null) Destroy(oldVis.gameObject);

        EnsureSharedMaterials();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        statusMat = new Material(shader) { color = new Color(0.95f, 0.16f, 0.12f) };
        statusMat.EnableKeyword("_EMISSION");
        statusMat.SetColor("_EmissionColor", new Color(1.4f, 0.18f, 0.12f));

        // 1 birim = 1 metre olacak şekilde parent scale telafisi
        float sx = Mathf.Max(0.1f, Mathf.Abs(transform.localScale.x));
        float sy = Mathf.Max(0.1f, Mathf.Abs(transform.localScale.y));
        float sz = Mathf.Max(0.1f, Mathf.Abs(transform.localScale.z));

        GameObject container = new GameObject("DoorVisuals");
        doorVisuals = container.transform;
        doorVisuals.SetParent(transform, false);
        doorVisuals.localPosition = Vector3.zero;
        doorVisuals.localRotation = Quaternion.identity;
        doorVisuals.localScale = new Vector3(1f / sx, 1f / sy, 1f / sz);

        // 1. Sabit Taş/Demir Kapı Kasası (Yan direkler + Üst Kiriş, y=-1.45 -> zemin 0.05 hizası)
        GameObject frame = new GameObject("DoorFrame");
        frame.transform.SetParent(doorVisuals, false);

        CreatePart("LeftPillar", frame.transform, new Vector3(-1.38f, 0.02f, 0f), new Vector3(0.24f, 2.94f, 0.54f), sharedFrameMat, false);
        CreatePart("RightPillar", frame.transform, new Vector3(1.38f, 0.02f, 0f), new Vector3(0.24f, 2.94f, 0.54f), sharedFrameMat, false);
        CreatePart("TopLintel", frame.transform, new Vector3(0f, 1.36f, 0f), new Vector3(3.0f, 0.30f, 0.58f), sharedFrameMat, false);

        // Üst kirişte ön & arka kilit durum lambası (Kapalı=Kırmızı, Açık=Yeşil)
        GameObject beaconF = CreatePart("StatusLight_F", frame.transform, new Vector3(0f, 1.36f, 0.30f), new Vector3(0.32f, 0.14f, 0.06f), statusMat, false);
        GameObject beaconB = CreatePart("StatusLight_B", frame.transform, new Vector3(0f, 1.36f, -0.30f), new Vector3(0.32f, 0.14f, 0.06f), statusMat, false);

        // 2. Çift Kanatlı Ağır Demir Kapı Kanatları (y=-0.12 -> tabanı y=-1.45 tam zeminde, yüksekliği 2.66m)
        leftClosedLocalPos = new Vector3(-0.63f, -0.12f, 0f);
        rightClosedLocalPos = new Vector3(0.63f, -0.12f, 0f);

        leftLeaf = BuildIronLeaf("LeftLeaf", leftClosedLocalPos, out leftLeafCol);
        rightLeaf = BuildIronLeaf("RightLeaf", rightClosedLocalPos, out rightLeafCol);
    }

    private Transform BuildIronLeaf(string leafName, Vector3 localPos, out Collider leafCol)
    {
        GameObject leaf = new GameObject(leafName);
        leaf.transform.SetParent(doorVisuals, false);
        leaf.transform.localPosition = localPos;
        leaf.transform.localRotation = Quaternion.identity;

        // Çarpışma için katı kapı kanadı collider'ı (açılınca hemen devre dışı kalır)
        BoxCollider col = leaf.AddComponent<BoxCollider>();
        col.size = new Vector3(1.26f, 2.66f, 0.24f);
        leafCol = col;

        // Ana çelik gövde plakası
        CreatePart("SteelPlate", leaf.transform, Vector3.zero, new Vector3(1.24f, 2.62f, 0.14f), sharedSteelMat, false);

        // Dış kalın çerçeve şeritleri
        CreatePart("FrameTop", leaf.transform, new Vector3(0f, 1.24f, 0f), new Vector3(1.26f, 0.14f, 0.22f), sharedDarkBarMat, false);
        CreatePart("FrameBot", leaf.transform, new Vector3(0f, -1.24f, 0f), new Vector3(1.26f, 0.14f, 0.22f), sharedDarkBarMat, false);
        CreatePart("FrameInner", leaf.transform, new Vector3(leafName == "LeftLeaf" ? 0.56f : -0.56f, 0f, 0f), new Vector3(0.12f, 2.60f, 0.22f), sharedDarkBarMat, false);

        // Dikey demir parmaklık kirişleri
        for (int b = -1; b <= 1; b++)
        {
            CreatePart($"Bar_{b}", leaf.transform, new Vector3(b * 0.34f, 0f, 0f), new Vector3(0.08f, 2.48f, 0.20f), sharedDarkBarMat, false);
        }

        // Yatay kilit kuşağı ve ortada kilit ışığı
        CreatePart("CrossBrace", leaf.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1.24f, 0.22f, 0.22f), sharedDarkBarMat, false);
        float lockX = leafName == "LeftLeaf" ? 0.44f : -0.44f;
        CreatePart("LockRune", leaf.transform, new Vector3(lockX, 0.05f, 0f), new Vector3(0.18f, 0.10f, 0.25f), statusMat, false);

        return leaf.transform;
    }

    private GameObject CreatePart(string partName, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = partName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (!keepCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }
        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
    }

    void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (!isOpen && player != null)
        {
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= openDistance)
            {
                Open();
            }
        }

        if (isOpen && openProgress < 1f)
        {
            openProgress = Mathf.MoveTowards(openProgress, 1f, Time.deltaTime / Mathf.Max(0.1f, openDuration));
            float smooth = Mathf.SmoothStep(0f, 1f, openProgress);

            if (leftLeaf != null)
            {
                leftLeaf.localPosition = leftClosedLocalPos + Vector3.left * (leafSlideDistance * smooth);
            }
            if (rightLeaf != null)
            {
                rightLeaf.localPosition = rightClosedLocalPos + Vector3.right * (leafSlideDistance * smooth);
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<Map10MandarinBullet>() != null)
        {
            Open();
        }
    }

    void OnCollisionEnter(Collision hit)
    {
        if (hit.gameObject.CompareTag("Player") || hit.gameObject.GetComponent<Map10MandarinBullet>() != null)
        {
            Open();
        }
    }

    public void Open()
    {
        if (isOpen) return;
        isOpen = true;

        // Geçişi ve NavMesh yolunu anında aç ki oyuncu ve canavarlar hiç takılmasın
        if (leftLeafCol != null) leftLeafCol.enabled = false;
        if (rightLeafCol != null) rightLeafCol.enabled = false;
        if (navObstacle != null) navObstacle.enabled = false;

        // Kilit ışıklarını yeşile çevir
        if (statusMat != null)
        {
            statusMat.color = new Color(0.18f, 0.95f, 0.42f);
            statusMat.SetColor("_EmissionColor", new Color(0.25f, 1.5f, 0.55f));
        }

        M10AudioManager.EnsureInstance().PlayDoorOpen();
        SpawnOpenSparks();
    }

    private void SpawnOpenSparks()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material sparkMat = new Material(shader) { color = new Color(1f, 0.72f, 0.25f) };
        sparkMat.EnableKeyword("_EMISSION");
        sparkMat.SetColor("_EmissionColor", new Color(1.6f, 0.8f, 0.2f));

        for (int i = 0; i < 6; i++)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "DoorSpark";
            spark.transform.position = transform.position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.8f, 1.8f), Random.Range(-0.2f, 0.2f));
            spark.transform.localScale = Vector3.one * Random.Range(0.06f, 0.11f);

            Collider c = spark.GetComponent<Collider>();
            if (c != null) Destroy(c);

            spark.GetComponent<Renderer>().sharedMaterial = sparkMat;

            Rigidbody rb = spark.AddComponent<Rigidbody>();
            rb.mass = 0.05f;
            rb.linearVelocity = (Vector3.up * 1.6f + Random.insideUnitSphere * 1.8f);

            Destroy(spark, 0.75f);
        }
    }
}
