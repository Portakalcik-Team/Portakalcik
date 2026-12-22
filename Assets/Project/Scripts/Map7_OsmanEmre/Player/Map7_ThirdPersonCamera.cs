using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Unity.Cinemachine;

// Map 7 kamera kontrolcüsü (Cinemachine ile, sadece First Person + çıkışta sinematik CM_Overview).
// - Normal oynanışta CM_FirstPerson aktiftir; mouse bakışı sürer (labirent yukarıdan görünmez).
// - Labirentin sonundaki OverviewZone içine girildiğinde CM_Overview (öncelik 20) devreye girer.
// - W09: Main Camera First Person çizerken gövde ShadowsOnly olur (kendi kafamızın içini görmeyiz),
//   ancak Scene View'da (Freeze-Frame Test) ve CM_Overview'da kaşifin tüm gövde animasyonları görünür!
public class Map7_ThirdPersonCamera : MonoBehaviour
{
    [Header("First person (CM_FirstPerson)")]
    [SerializeField] private float eyeHeight = 0.6f;            // oyuncu merkezinden göz yüksekliği
    [SerializeField] private float fpMinPitch = -80f;           // en fazla yukarı bakış
    [SerializeField] private float fpMaxPitch = 80f;            // en fazla aşağı bakış
    [SerializeField] private float nearClip = 0.05f;            // first person'da yakın kesme mesafesi

    [Header("Ortak")]
    [SerializeField] private float yaw = 180f;                  // başlangıç yatay açı
    [SerializeField] private float pitch = 10f;                 // başlangıç dikey açı
    [SerializeField] private float mouseSensitivity = 0.15f;    // piksel başına derece
    [SerializeField] private bool lockCursor = true;            // oyun başında imleci kilitle

    // CM_Overview aktif değilken First Person modundayız (Meyve Kepçesi buna bakar)
    public bool IsFirstPerson => !(cmOverview != null && cmOverview.gameObject.activeInHierarchy);

    private const string RigName = "Map7_CameraRig";

    private Camera mainCam;
    private Transform target;            // oyuncu
    private Transform eyePoint;          // oyuncunun gözü
    private Renderer[] bodyRenderers;

    private CinemachineBrain brain;
    private CinemachineCamera cmFirst, cmOverview;
    private CinemachinePanTilt panTilt;

    void Awake()
    {
        mainCam = GetComponent<Camera>();
        EnsureRig();
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        SetBodyShadowsOnly(false);
        SetCursorLocked(false);
    }

    void Start()
    {
        SetCursorLocked(lockCursor);
    }

    // ---------- Kamera bazlı gövde görünürlüğü (Scene View'da görünür, FP Game View'da ShadowsOnly) ----------

    void OnBeginCameraRendering(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam == mainCam && IsFirstPerson)
            SetBodyShadowsOnly(true);
    }

    void OnEndCameraRendering(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam == mainCam)
            SetBodyShadowsOnly(false);
    }

    public void InvalidateBodyRenderers()
    {
        bodyRenderers = null;
    }

    // Harita büyüdüğünde (29×29) sinematik çıkış kamerasını gerçek çıkış kapısının üstüne taşır
    public static void PlaceOverviewNearExit(Vector3 exitPos)
    {
        GameObject rootGO = GameObject.Find(RigName);
        if (rootGO == null) return;
        Transform root = rootGO.transform;

        Transform zone = root.Find("OverviewZone");
        if (zone != null)
            zone.position = exitPos + new Vector3(-4f, 1.5f, 0f);

        Transform ov = root.Find("CM_Overview");
        if (ov != null)
        {
            ov.position = exitPos + new Vector3(-4f, 28f, -18f);
            ov.rotation = Quaternion.Euler(58f, 0f, 0f);
        }
    }

    void SetBodyShadowsOnly(bool shadowsOnly)
    {
        if (target == null) return;
        if (bodyRenderers == null || bodyRenderers.Length == 0)
        {
            Transform vis = target.Find("Visual");
            if (vis != null) bodyRenderers = vis.GetComponentsInChildren<Renderer>(true);
        }
        if (bodyRenderers == null) return;

        ShadowCastingMode mode = shadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        foreach (Renderer r in bodyRenderers)
            if (r != null) r.shadowCastingMode = mode;
    }

    // ---------- Rig kurulumu ----------

    // Sahnede Brain, CM_FirstPerson, CM_Overview ve OverviewZone yoksa kurar; eski CM_Follow varsa kapatır.
    [ContextMenu("Setup Cinemachine Rig")]
    public void EnsureRig()
    {
        // 1) Brain: Main Camera'yı Cinemachine kameralarına bağlar
        brain = GetComponent<CinemachineBrain>();
        if (brain == null)
        {
            brain = gameObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.5f);
        }

        // 2) Rig kökü
        GameObject rootGO = GameObject.Find(RigName);
        if (rootGO == null) rootGO = new GameObject(RigName);
        Transform root = rootGO.transform;

        // Sahnede önceden kalmış CM_Follow (third person) varsa kapat
        Transform oldFollow = root.Find("CM_Follow");
        if (oldFollow != null) oldFollow.gameObject.SetActive(false);

        // 3) CM_FirstPerson: ana oynanış kamerası (öncelik 10)
        Transform t = root.Find("CM_FirstPerson");
        if (t == null)
        {
            GameObject go = new GameObject("CM_FirstPerson");
            go.transform.SetParent(root, false);
            cmFirst = go.AddComponent<CinemachineCamera>();
            cmFirst.Lens.FieldOfView = 75f;
            cmFirst.Lens.NearClipPlane = nearClip;
            cmFirst.Priority.Value = 10;

            go.AddComponent<CinemachineHardLockToTarget>();          // oyuncunun gözüne kilitlenir
            panTilt = go.AddComponent<CinemachinePanTilt>();         // mouse ile bakış yönü
            panTilt.PanAxis.Value = yaw;
            panTilt.PanAxis.Recentering.Enabled = false;
            panTilt.TiltAxis.Range = new Vector2(fpMinPitch, fpMaxPitch);
            panTilt.TiltAxis.Value = Mathf.Clamp(pitch, fpMinPitch, fpMaxPitch);
            panTilt.TiltAxis.Recentering.Enabled = false;

            go.AddComponent<CinemachineImpulseListener>();           // sarsıntıyı dinler
            go.SetActive(true);
        }
        else
        {
            cmFirst = t.GetComponent<CinemachineCamera>();
            if (cmFirst != null) cmFirst.Priority.Value = 10;
            t.gameObject.SetActive(true);
        }
        if (cmFirst != null) panTilt = cmFirst.GetComponent<CinemachinePanTilt>();

        // 4) CM_Overview + OverviewZone: labirent sonu çıkış bölgesinde sinematik tepe açısı (öncelik 20)
        t = root.Find("CM_Overview");
        if (t == null)
        {
            GameObject go = new GameObject("CM_Overview");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(28f, 32f, -52f);
            go.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
            cmOverview = go.AddComponent<CinemachineCamera>();
            cmOverview.Lens.FieldOfView = 60f;
            cmOverview.Priority.Value = 20;
            go.AddComponent<CinemachineImpulseListener>();
            go.SetActive(false);                                      // bölgeye girince açılır
        }
        else
        {
            cmOverview = t.GetComponent<CinemachineCamera>();
            if (cmOverview != null) cmOverview.Priority.Value = 20;
        }

        if (root.Find("OverviewZone") == null && cmOverview != null)
        {
            GameObject zone = new GameObject("OverviewZone");
            zone.transform.SetParent(root, false);
            zone.transform.position = new Vector3(28f, 2f, -30f);
            BoxCollider box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(20f, 8f, 14f);
            zone.AddComponent<Map7_CameraZone>().Configure(cmOverview.gameObject);
        }
    }

    // ---------- Her kare ----------

    void Update()
    {
        // Oyun bittiyse (Game Over ekranı açık) imleci kilitleme!
        if (Time.timeScale == 0f) return;

        // Esc: imleci bırak, sol tık: tekrar kilitle
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);
        else if (lockCursor && Cursor.lockState != CursorLockMode.Locked &&
                 Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            SetCursorLocked(true);
    }

    void LateUpdate()
    {
        if (Time.timeScale == 0f) return;

        // Oyuncu MapGenerator tarafından oyun başında oluşturulduğu için çalışma anında bul
        if (target == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            target = p.transform;
            bodyRenderers = null;
            eyePoint = FindOrCreateChild(target, "Map7_EyePoint", new Vector3(0f, eyeHeight, 0f));

            if (cmFirst != null) cmFirst.Follow = eyePoint;
        }

        // Mouse ile kamerayı döndür (sadece imleç kilitliyken)
        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * mouseSensitivity;
            pitch -= delta.y * mouseSensitivity;
        }
        yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
        pitch = Mathf.Clamp(pitch, fpMinPitch, fpMaxPitch);

        if (panTilt != null)
        {
            panTilt.PanAxis.Value = yaw;
            panTilt.TiltAxis.Value = pitch;
        }
    }

    static Transform FindOrCreateChild(Transform parent, string childName, Vector3 localPos)
    {
        Transform c = parent.Find(childName);
        if (c == null)
        {
            c = new GameObject(childName).transform;
            c.SetParent(parent, false);
        }
        c.localPosition = localPos;
        return c;
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
