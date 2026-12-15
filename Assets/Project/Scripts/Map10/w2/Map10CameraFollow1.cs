using UnityEngine;
using UnityEngine.InputSystem;

public class Map10CameraFollow : MonoBehaviour
{
    public static Map10CameraFollow Instance { get; private set; }

    [Header("FPV Hedef ve Göz Seviyesi")]
    [SerializeField] private Transform target;
    [SerializeField] private float eyeHeight = 1.35f;
    [SerializeField] private float eyeForwardOffset = 0.15f;

    [Header("Fare Hassasiyeti")]
    [SerializeField] private float mouseSensitivity = 2.2f;
    [SerializeField] private float minPitch = -75f;
    [SerializeField] private float maxPitch = 75f;

    [Header("Eldeki Silah ve Mandalina Ayarları")]
    [SerializeField] private bool showWeapon = true;
    [SerializeField] private GameObject customWeaponPrefab;
    [SerializeField] private Vector3 gunOffset = new Vector3(0.24f, -0.20f, 0.38f);
    [SerializeField] private Vector3 gunRotation = new Vector3(1.5f, -4.5f, 1.5f);
    [SerializeField] private float weaponTargetLength = 0.56f;
    [SerializeField] private bool showLeftHandMandarin = true;
    [SerializeField] private Vector3 leftHandMandarinOffset = new Vector3(-0.24f, -0.22f, 0.46f);
    [SerializeField] private RuntimeAnimatorController heldMandarinController;

    private float pitch = 0f;
    private float yaw = 0f;
    private float shakeTimer = 0f;
    private float shakeMagnitude = 0.4f;

    // Eldeki silah parçaları ve animasyon
    private Transform gunContainer;
    private Transform gunBarrel;
    private Transform gunAmmoDisplay;
    private Transform leftHandMandarinRoot;
    private Renderer leftHandModelRenderer;
    private Material normalHandMat;
    private Material heavyHandMat;
    private Map10PlayerCarry playerCarry;
    private float recoilAmount = 0f;
    private float recoilPitch = 0f;
    private float bobTimer = 0f;
    private float hitMarkerTimer = 0f;

    // Bitiş (Finish) göğe yükselme sinematik kamerası
    private bool isFinishCinematic = false;
    private Vector3 finishStartPos;
    private Vector3 finishBackDir;
    private float finishElapsed = 0f;
    private float startPitch = 0f;
    private float startYaw = 0f;

    void Awake()
    {
        if (GetComponent<Camera>() == null)
        {
            enabled = false;
            return;
        }

        Instance = this;
        isFinishCinematic = false;
        if (!gameObject.CompareTag("MainCamera"))
        {
            gameObject.tag = "MainCamera";
        }
    }

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (target != null)
        {
            yaw = target.eulerAngles.y;
            playerCarry = target.GetComponent<Map10PlayerCarry>();
        }

        // Duvarların uzakta kaybolmaması ve ufkun gözükmemesi için görüş mesafesini artır
        Camera cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.farClipPlane = 200f;
        }

        // Fare imlecini kilitle ve gizle (FPS modu)
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Eldeki silahı ve mandalinayı oluştur
        if (showWeapon)
        {
            BuildFPSWeapon();
        }
        if (showLeftHandMandarin)
        {
            BuildLeftHandMandarin();
        }
    }

    private RuntimeAnimatorController ResolveHeldMandarinController()
    {
        if (heldMandarinController != null) return heldMandarinController;

#if UNITY_EDITOR
        heldMandarinController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Project/Art/M10_Anim/M10_Mandalina.controller"
        );
#endif
        return heldMandarinController;
    }

    private Transform CreateSalinimChild(Transform parent)
    {
        GameObject salinimObj = new GameObject("Salinim");
        Transform salinim = salinimObj.transform;
        salinim.SetParent(parent);
        salinim.localPosition = Vector3.zero;
        salinim.localRotation = Quaternion.identity;
        salinim.localScale = Vector3.one;

        Animator anim = salinimObj.AddComponent<Animator>();
        anim.applyRootMotion = false;
        RuntimeAnimatorController ctrl = ResolveHeldMandarinController();
        if (ctrl != null)
        {
            anim.runtimeAnimatorController = ctrl;
        }

        return salinim;
    }

    public void Shake(float duration = 1.2f, float magnitude = 0.4f)
    {
        shakeTimer = duration;
        shakeMagnitude = magnitude;
    }

    public void SetCustomWeaponPrefab(GameObject prefab)
    {
        if (prefab != null) customWeaponPrefab = prefab;
    }

    /// <summary>
    /// Ateş edildiğinde silahın geriye tepme efekti
    /// </summary>
    public void TriggerGunRecoil()
    {
        recoilAmount = 0.08f;
        recoilPitch = 7.5f;
    }

    public void TriggerHitMarker()
    {
        hitMarkerTimer = 0.18f;
    }

    /// <summary>
    /// Finishe gelince eldeki silah/mandalinayı gizleyip kamerayı yavaşça göğe yükseltir.
    /// </summary>
    public void StartFinishCinematic(Vector3 playerPos)
    {
        if (isFinishCinematic) return;
        isFinishCinematic = true;
        finishElapsed = 0f;
        finishStartPos = transform.position;
        startPitch = pitch;
        startYaw = yaw;

        finishBackDir = -transform.forward;
        finishBackDir.y = 0f;
        if (finishBackDir.sqrMagnitude < 0.01f) finishBackDir = Vector3.back;
        finishBackDir.Normalize();

        if (gunContainer != null) gunContainer.gameObject.SetActive(false);
        if (leftHandMandarinRoot != null) leftHandMandarinRoot.gameObject.SetActive(false);

        Camera cam = GetComponent<Camera>();
        if (cam != null) cam.farClipPlane = 400f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private GameObject ResolveCustomWeaponPrefab()
    {
        if (customWeaponPrefab != null) return customWeaponPrefab;

#if UNITY_EDITOR
        customWeaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Awbmecreations/Free Low Poly Weapons/Prefabs/Weapon_3 New.prefab"
        );
#endif
        return customWeaponPrefab;
    }

    private Bounds CalculateSpaceLocalBounds(Transform spaceRoot, Transform targetHierarchy)
    {
        MeshFilter[] filters = targetHierarchy.GetComponentsInChildren<MeshFilter>(true);
        bool hasAny = false;
        Bounds total = new Bounds();

        foreach (MeshFilter mf in filters)
        {
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Vector3 c = mb.center;
            Vector3 e = mb.extents;

            for (int ix = -1; ix <= 1; ix += 2)
            for (int iy = -1; iy <= 1; iy += 2)
            for (int iz = -1; iz <= 1; iz += 2)
            {
                Vector3 localPt = c + new Vector3(e.x * ix, e.y * iy, e.z * iz);
                Vector3 spacePt = spaceRoot.InverseTransformPoint(mf.transform.TransformPoint(localPt));
                if (!hasAny)
                {
                    total = new Bounds(spacePt, Vector3.zero);
                    hasAny = true;
                }
                else
                {
                    total.Encapsulate(spacePt);
                }
            }
        }

        return hasAny ? total : new Bounds(Vector3.zero, Vector3.one * 0.2f);
    }

    private Transform FindChildContaining(Transform parent, string token)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c.name.ToLower().Contains(token)) return c;
            Transform nested = FindChildContaining(c, token);
            if (nested != null) return nested;
        }
        return null;
    }

    private void BuildFPSWeapon()
    {
        // Varsa eskisi silinsin
        Transform old = transform.Find("FPSGunContainer");
        if (old != null) Destroy(old.gameObject);

        GameObject container = new GameObject("FPSGunContainer");
        gunContainer = container.transform;
        gunContainer.SetParent(transform);
        gunContainer.localPosition = gunOffset;
        gunContainer.localRotation = Quaternion.Euler(gunRotation);

        // Salınım animasyonu için ara boş obje (FPSGunContainer'ın konumu/tepmesi bozulmasın)
        Transform salinim = CreateSalinimChild(gunContainer);

        GameObject weaponPrefab = ResolveCustomWeaponPrefab();
        if (weaponPrefab != null)
        {
            GameObject weapon = Instantiate(weaponPrefab, salinim);
            weapon.name = "FPSRifleModel";
            weapon.transform.localPosition = Vector3.zero;
            weapon.transform.localRotation = Quaternion.identity;
            weapon.transform.localScale = Vector3.one;

            foreach (Collider c in weapon.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }

            // Namlu eksenini (+Z ileri, dipçik -Z geri) ve FPS görüş boyutunu otomatik hizala
            Bounds b = CalculateSpaceLocalBounds(salinim, weapon.transform);
            if (b.size.x > b.size.z * 1.15f)
            {
                weapon.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                b = CalculateSpaceLocalBounds(salinim, weapon.transform);
            }

            Transform stockTr = FindChildContaining(weapon.transform, "stock");
            if (stockTr != null)
            {
                Bounds stockB = CalculateSpaceLocalBounds(salinim, stockTr);
                if (stockB.center.z > b.center.z)
                {
                    weapon.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * weapon.transform.localRotation;
                    b = CalculateSpaceLocalBounds(salinim, weapon.transform);
                }
            }

            float maxLen = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (maxLen > 0.001f)
            {
                float scaleFactor = Mathf.Max(0.25f, weaponTargetLength) / maxLen;
                weapon.transform.localScale = Vector3.one * scaleFactor;
                b = CalculateSpaceLocalBounds(salinim, weapon.transform);
            }

            // Dipçik kameranın sağ alt arkasına gizlensin, gövde ve namlu temizce öne uzansın
            weapon.transform.localPosition = new Vector3(-b.center.x, -b.center.y, -b.center.z + 0.06f);
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material metalMat = new Material(shader) { color = new Color(0.25f, 0.28f, 0.32f) }; // Silah gövdesi
        Material orangeMat = new Material(shader) { color = new Color(1f, 0.5f, 0f) };        // Turuncu mandalina detayları
        Material leafMat = new Material(shader) { color = new Color(0.2f, 0.78f, 0.25f) };    // Yeşil mandalina yaprağı
        Material gripMat = new Material(shader) { color = new Color(0.18f, 0.12f, 0.08f) };    // Kabza kahverengisi

        // 1. Silah Gövdesi (Body)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "GunBody";
        body.transform.SetParent(salinim);
        body.transform.localPosition = new Vector3(0f, 0f, 0f);
        body.transform.localScale = new Vector3(0.08f, 0.1f, 0.28f);
        StripCollider(body);
        body.GetComponent<Renderer>().material = metalMat;

        // 2. Namlu (Barrel)
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "GunBarrel";
        gunBarrel = barrel.transform;
        gunBarrel.SetParent(salinim);
        gunBarrel.localPosition = new Vector3(0f, 0.02f, 0.16f);
        gunBarrel.localScale = new Vector3(0.065f, 0.1f, 0.065f);
        gunBarrel.localRotation = Quaternion.Euler(90f, 0f, 0f);
        StripCollider(barrel);
        barrel.GetComponent<Renderer>().material = metalMat;

        // 3. Mandalina Yükleme Yuvası / Şarjör
        GameObject chamber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        chamber.name = "AmmoChamber";
        gunAmmoDisplay = chamber.transform;
        gunAmmoDisplay.SetParent(salinim);
        gunAmmoDisplay.localPosition = new Vector3(0f, 0.07f, -0.02f);
        gunAmmoDisplay.localScale = new Vector3(0.075f, 0.068f, 0.075f);
        StripCollider(chamber);
        chamber.GetComponent<Renderer>().material = orangeMat;

        GameObject chamberLeaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        chamberLeaf.name = "AmmoLeaf";
        chamberLeaf.transform.SetParent(gunAmmoDisplay);
        chamberLeaf.transform.localPosition = new Vector3(0.12f, 0.5f, 0f);
        chamberLeaf.transform.localScale = new Vector3(0.38f, 0.16f, 0.22f);
        chamberLeaf.transform.localRotation = Quaternion.Euler(15f, 25f, 15f);
        StripCollider(chamberLeaf);
        chamberLeaf.GetComponent<Renderer>().material = leafMat;

        // 4. Kabza (Grip)
        GameObject grip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        grip.name = "GunGrip";
        grip.transform.SetParent(salinim);
        grip.transform.localPosition = new Vector3(0f, -0.09f, -0.05f);
        grip.transform.localScale = new Vector3(0.065f, 0.12f, 0.07f);
        grip.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        StripCollider(grip);
        grip.GetComponent<Renderer>().material = gripMat;
    }

    private void BuildLeftHandMandarin()
    {
        Transform old = transform.Find("El_Mandalina");
        if (old != null) Destroy(old.gameObject);

        GameObject root = new GameObject("El_Mandalina");
        leftHandMandarinRoot = root.transform;
        leftHandMandarinRoot.SetParent(transform);
        leftHandMandarinRoot.localPosition = leftHandMandarinOffset;
        leftHandMandarinRoot.localRotation = Quaternion.identity;
        leftHandMandarinRoot.localScale = Vector3.one;

        Transform salinim = CreateSalinimChild(leftHandMandarinRoot);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        normalHandMat = new Material(shader) { color = new Color(1f, 0.52f, 0.04f) };
        heavyHandMat = new Material(shader) { color = new Color(1f, 0.78f, 0.08f) };
        heavyHandMat.EnableKeyword("_EMISSION");
        heavyHandMat.SetColor("_EmissionColor", new Color(0.65f, 0.32f, 0.02f));
        Material leafMat = new Material(shader) { color = new Color(0.2f, 0.78f, 0.25f) };

        GameObject model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        model.name = "Model";
        model.transform.SetParent(salinim);
        model.transform.localPosition = Vector3.zero;
        model.transform.localScale = new Vector3(0.11f, 0.095f, 0.11f);
        StripCollider(model);
        leftHandModelRenderer = model.GetComponent<Renderer>();
        if (leftHandModelRenderer != null) leftHandModelRenderer.material = normalHandMat;

        GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaf.name = "Leaf";
        leaf.transform.SetParent(model.transform);
        leaf.transform.localPosition = new Vector3(0.12f, 0.52f, 0f);
        leaf.transform.localScale = new Vector3(0.36f, 0.16f, 0.22f);
        leaf.transform.localRotation = Quaternion.Euler(15f, 30f, 18f);
        StripCollider(leaf);
        leaf.GetComponent<Renderer>().material = leafMat;

        UpdateLeftHandMandarinVisibility();
    }

    private void UpdateLeftHandMandarinVisibility()
    {
        if (leftHandMandarinRoot == null) return;
        if (playerCarry == null && target != null)
        {
            playerCarry = target.GetComponent<Map10PlayerCarry>();
        }

        bool hasHeavy = playerCarry != null && playerCarry.HeavyMandarinCount > 0;
        bool hasNormal = playerCarry != null && playerCarry.MandarinCount > 0;
        bool visible = hasHeavy || hasNormal;

        if (leftHandMandarinRoot.gameObject.activeSelf != visible)
        {
            leftHandMandarinRoot.gameObject.SetActive(visible);
        }

        if (visible)
        {
            Vector3 targetScale = hasHeavy ? Vector3.one * 1.75f : Vector3.one;
            leftHandMandarinRoot.localScale = Vector3.Lerp(leftHandMandarinRoot.localScale, targetScale, Time.deltaTime * 12f);

            if (leftHandModelRenderer != null)
            {
                Material desiredMat = hasHeavy ? heavyHandMat : normalHandMat;
                if (desiredMat != null && leftHandModelRenderer.sharedMaterial != desiredMat)
                {
                    leftHandModelRenderer.sharedMaterial = desiredMat;
                }
            }
        }
    }

    private void StripCollider(GameObject obj)
    {
        Collider c = obj.GetComponent<Collider>();
        if (c != null)
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
    }

    void Update()
    {
        if (isFinishCinematic)
        {
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            return;
        }

        if (M10AudioManager.IsSettingsOpen || M10Round.Stopped)
        {
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (M10AudioManager.IsSettingsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                M10AudioManager.Instance?.CloseSettingsPanel();
            }
            return;
        }

        // Escape tuşuna basınca fare kilidini aç / kapat
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // Fare girdisi ile kamera bakışı
        if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue() * mouseSensitivity * 0.1f;

            yaw += mouseDelta.x;
            pitch -= mouseDelta.y;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            // Karakterin rotasyonunu yatayda (yaw) döndür
            if (target != null)
            {
                target.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        // Silah süzülmesi, tepme (Bobbing & Recoil) ve eldeki mandalina görünürlüğü
        if (hitMarkerTimer > 0f) hitMarkerTimer -= Time.deltaTime;
        UpdateWeaponAnimation();
        UpdateLeftHandMandarinVisibility();
    }

    private void UpdateWeaponAnimation()
    {
        if (gunContainer == null) return;

        // Geriye tepme ve namlu şahlanması sönümlenmesi
        recoilAmount = Mathf.Lerp(recoilAmount, 0f, Time.deltaTime * 14f);
        recoilPitch = Mathf.Lerp(recoilPitch, 0f, Time.deltaTime * 14f);

        // Yürüme salınımı (Bobbing)
        Vector3 bobOffset = Vector3.zero;
        if (target != null)
        {
            Rigidbody rb = target.GetComponent<Rigidbody>();
            if (rb != null)
            {
                float speed = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude;
                if (speed > 0.1f)
                {
                    bobTimer += Time.deltaTime * 8f;
                    bobOffset.x = Mathf.Cos(bobTimer) * 0.015f;
                    bobOffset.y = Mathf.Sin(bobTimer * 2f) * 0.012f;
                }
            }
        }

        // Silah pozisyonunu ve tepme açısını güncelle
        Vector3 targetPos = gunOffset + bobOffset - Vector3.forward * recoilAmount;
        gunContainer.localPosition = Vector3.Lerp(gunContainer.localPosition, targetPos, Time.deltaTime * 18f);
        gunContainer.localRotation = Quaternion.Euler(gunRotation + new Vector3(-recoilPitch, 0f, 0f));
    }

    void LateUpdate()
    {
        if (isFinishCinematic)
        {
            finishElapsed += Time.unscaledDeltaTime;

            // Çok yavaş ve sinematik biçimde göğe yükseliş + hafif geri çekilme
            float riseHeight = finishElapsed * 1.65f;
            float backDrift = Mathf.Min(18f, finishElapsed * 0.45f);
            Vector3 cinematicPos = finishStartPos + Vector3.up * riseHeight + finishBackDir * backDrift;

            if (shakeTimer > 0f)
            {
                cinematicPos += Random.insideUnitSphere * shakeMagnitude;
                shakeTimer -= Time.unscaledDeltaTime;
            }

            float pitchProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(finishElapsed / 6f));
            float cinematicPitch = Mathf.Lerp(startPitch, 60f, pitchProgress);
            float cinematicYaw = startYaw + finishElapsed * 3.5f;

            transform.position = cinematicPos;
            transform.rotation = Quaternion.Euler(cinematicPitch, cinematicYaw, 0f);
            return;
        }

        if (target == null) return;

        // Göz seviyesi FPV pozisyonu
        Vector3 eyePos = target.position + Vector3.up * eyeHeight + target.forward * eyeForwardOffset;

        // Kamera sarsıntısı varsa ekle
        if (shakeTimer > 0f)
        {
            eyePos += Random.insideUnitSphere * shakeMagnitude;
            shakeTimer -= Time.deltaTime;
        }

        transform.position = eyePos;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void OnGUI()
    {
        if (isFinishCinematic || M10AudioManager.IsSettingsOpen || M10Round.Stopped) return;

        // Ekranın tam ortasına şık küçük bir Nişangah (Crosshair)
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            float centerX = Screen.width / 2f;
            float centerY = Screen.height / 2f;
            float size = 4f;

            GUI.color = new Color(1f, 0.8f, 0.2f, 0.85f); // Tatlı sarı/turuncu nokta
            GUI.DrawTexture(new Rect(centerX - size / 2f, centerY - size / 2f, size, size), Texture2D.whiteTexture);

            // Minik artı çizgileri
            float lineLen = 6f;
            float lineThick = 1.5f;
            GUI.DrawTexture(new Rect(centerX - 10f - lineLen, centerY - lineThick / 2f, lineLen, lineThick), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX + 10f, centerY - lineThick / 2f, lineLen, lineThick), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX - lineThick / 2f, centerY - 10f - lineLen, lineThick, lineLen), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX - lineThick / 2f, centerY + 10f, lineThick, lineLen), Texture2D.whiteTexture);

            // Vuruş isabet göstergesi (Hit Marker)
            if (hitMarkerTimer > 0f)
            {
                GUI.color = new Color(1f, 0.25f, 0.1f, Mathf.Clamp01(hitMarkerTimer * 6f));
                float hm = 7f;
                GUI.DrawTexture(new Rect(centerX - hm - 3f, centerY - hm - 3f, 5f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(centerX + hm - 2f, centerY - hm - 3f, 5f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(centerX - hm - 3f, centerY + hm + 1f, 5f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(centerX + hm - 2f, centerY + hm + 1f, 5f, 2f), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }
    }
}
