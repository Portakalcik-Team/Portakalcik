using UnityEngine;

[ExecuteAlways]
public class Map10Enemy : MonoBehaviour
{
    [Header("Canavar Can Ayarları")]
    [SerializeField] private int maxHealth = 5; // 4-5 vuruşta ölme
    [SerializeField] private int currentHealth;

    [Header("Yapay Zeka ve Takip (Agro)")]
    [SerializeField] private float detectRadius = 8f;   // Oyuncuyu fark etme menzili
    [SerializeField] private float loseRadius = 20f;    // Takibi bırakma menzili (oyuncu bu kadar uzaklaşınca bırakır)
    [SerializeField] private float moveSpeed = 2.8f;    // Takip hızı
    [SerializeField] private float rotationSpeed = 6f;  // Dönüş hızı

    [Header("Görsel Renkler")]
    [SerializeField] private Color bodyColor = new Color(0.15f, 0.04f, 0.15f);   // Koyu mor canavar gövdesi
    [SerializeField] private Color eyeColor = new Color(1f, 0.15f, 0.1f);        // Parlayan kırmızı gözler
    [SerializeField] private Color hornColor = new Color(0.2f, 0.05f, 0.25f);    // Sivri boynuzlar
    [SerializeField] private Color teethColor = new Color(0.95f, 0.95f, 0.85f);  // Sivri dişler

    [Header("Özel 3D Canavar Modeli")]
    [SerializeField] private GameObject customMonsterPrefab;

    private const string DefaultMonsterPrefabPath = "Assets/Project/Art/Prefabs/Map10_Ygt/M10_MonsterModel.prefab";

    private Transform playerTransform;
    private Rigidbody rb;
    private bool isAggro = false;
    private Transform visualContainer;
    private Transform leftEye, rightEye;
    private Vector3 spawnPosition;
    private float hitFlashTimer = 0f;
    private Renderer[] bodyRenderers;
    private Color[] originalRendererColors;
    private Color originalBodyColor;
    private AudioSource enemyAudio;
    private float footstepTimer = 0f;
    private float biteTimer = 0f;
    private float lastScreamTime = -10f;
    private bool isDead = false;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    void OnEnable()
    {
        SetupEnemyVisuals();
    }

    void Start()
    {
        // Güvenlik: Eğer inspector'dan 0 girilmiş veya kapatılmışsa otomatik düzelt
        if (detectRadius <= 0.1f) detectRadius = 8f;
        if (loseRadius <= detectRadius) loseRadius = 20f;
        if (moveSpeed <= 0.1f) moveSpeed = 2.8f;
        if (rotationSpeed <= 0.1f) rotationSpeed = 6f;
        if (maxHealth <= 0) maxHealth = 5;

        currentHealth = maxHealth;
        spawnPosition = transform.position;

        rb = GetComponent<Rigidbody>();
        if (rb == null && Application.isPlaying)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.mass = 2f;
        }

        // Oyuncunun canavarın üstünden takılmadan zıplayıp aşabilmesi için kaygan Kapsül Collider
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            if (Application.isPlaying) Destroy(box);
            else DestroyImmediate(box);
        }

        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule == null) capsule = gameObject.AddComponent<CapsuleCollider>();

        // Görsel gövdeyle birebir örtüşen, parent scale'den bağımsız dünya boyutlu kapsül collider
        float sx = Mathf.Max(0.2f, Mathf.Abs(transform.localScale.x));
        float sy = Mathf.Max(0.2f, Mathf.Abs(transform.localScale.y));
        float sz = Mathf.Max(0.2f, Mathf.Abs(transform.localScale.z));
        float sXZ = Mathf.Max(sx, sz);

        capsule.center = new Vector3(0f, 0.625f / sy, 0f);
        capsule.radius = 0.44f / sXZ;
        capsule.height = 1.25f / sy;

        // Pürüzsüz kaygan materyal (sıkışınca zıplayıp üstünden rahatça kayabilsin)
        PhysicsMaterial slickMat = new PhysicsMaterial("MonsterSlick")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        capsule.material = slickMat;

        SetupEnemyVisuals();

        if (Application.isPlaying)
        {
            FindPlayer();
            SetupEnemyAudio();
        }
    }

    private void SetupEnemyAudio()
    {
        enemyAudio = GetComponent<AudioSource>();
        if (enemyAudio == null)
        {
            enemyAudio = gameObject.AddComponent<AudioSource>();
        }
        enemyAudio.playOnAwake = false;
        enemyAudio.loop = false;
        enemyAudio.spatialBlend = 0.85f;
        enemyAudio.minDistance = 2f;
        enemyAudio.maxDistance = 18f;
        enemyAudio.rolloffMode = AudioRolloffMode.Linear;
        enemyAudio.volume = M10AudioManager.Instance != null ? M10AudioManager.Instance.MonsterVolume : 0.8f;
    }

    private void FindPlayer()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    public void SetMonsterModelPrefab(GameObject prefab, bool forceRebuild = false)
    {
        if (prefab == null) return;

        bool changed = customMonsterPrefab != prefab;
        customMonsterPrefab = prefab;

        Transform existing = transform.Find("EnemyVisuals");
        bool needsUpgrade = existing == null || existing.Find("CustomMonsterModel") == null;

        if (forceRebuild || changed || needsUpgrade)
        {
            if (existing != null)
            {
                DestroyVisualObject(existing.gameObject);
            }
            visualContainer = null;
            SetupEnemyVisuals();
        }
    }

    private GameObject ResolveCustomMonsterPrefab()
    {
        if (customMonsterPrefab != null) return customMonsterPrefab;

#if UNITY_EDITOR
        customMonsterPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(DefaultMonsterPrefabPath);
#endif
        return customMonsterPrefab;
    }

    private void DestroyVisualObject(GameObject go)
    {
        if (go == null) return;
        go.name = "EnemyVisuals_Old";
        go.transform.SetParent(null, false);
        if (Application.isPlaying)
        {
            Destroy(go);
        }
        else
        {
            DestroyImmediate(go);
        }
    }

    private Vector3 ComputeCompensatedVisualScale(float targetScaleMultiplier)
    {
        Vector3 parentScale = transform.localScale;
        return new Vector3(
            (Mathf.Abs(parentScale.x) > 0.0001f ? 1f / Mathf.Abs(parentScale.x) : 1f) * targetScaleMultiplier,
            (Mathf.Abs(parentScale.y) > 0.0001f ? 1f / Mathf.Abs(parentScale.y) : 1f) * targetScaleMultiplier,
            (Mathf.Abs(parentScale.z) > 0.0001f ? 1f / Mathf.Abs(parentScale.z) : 1f) * targetScaleMultiplier
        );
    }

    public void SetupEnemyVisuals()
    {
        // Orijinal kaba küp MeshRenderer'ını gizle
        MeshRenderer baseRend = GetComponent<MeshRenderer>();
        if (baseRend != null)
        {
            baseRend.enabled = false;
        }

        GameObject modelPrefab = ResolveCustomMonsterPrefab();
        Transform existing = transform.Find("EnemyVisuals");

        if (existing != null)
        {
            Transform customTr = existing.Find("CustomMonsterModel");
            bool hasCustom = customTr != null;
            bool hasStrayCam = existing.GetComponentInChildren<Camera>(true) != null;
            if ((!hasCustom || hasStrayCam) && modelPrefab != null)
            {
                DestroyVisualObject(existing.gameObject);
            }
            else
            {
                existing.localScale = ComputeCompensatedVisualScale(hasCustom ? 1f : 0.55f);
                visualContainer = existing;
                leftEye = existing.Find("LeftEye");
                rightEye = existing.Find("RightEye");
                if (hasCustom) SanitizeCustomMonsterInstance(customTr.gameObject);
                CacheRendererColors(existing);
                return;
            }
        }

        BuildMonsterVisuals();
    }

    /// <summary>
    /// Canavara gerçekçi ve korkutucu bir canavar görünümü verir
    /// </summary>
    private void BuildMonsterVisuals()
    {
        GameObject container = new GameObject("EnemyVisuals");
        visualContainer = container.transform;
        visualContainer.SetParent(transform);
        visualContainer.localPosition = Vector3.zero;
        visualContainer.localRotation = Quaternion.identity;

        GameObject modelPrefab = ResolveCustomMonsterPrefab();
        if (modelPrefab != null)
        {
            // Özel 3D model prefab'ı zaten 0.98m minyon yüksekliğe normalize edilmiştir; ekstra 0.55 küçültme uygulamayız
            visualContainer.localScale = ComputeCompensatedVisualScale(1f);

            GameObject instance = null;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                instance = UnityEditor.PrefabUtility.InstantiatePrefab(modelPrefab, visualContainer) as GameObject;
            }
#endif
            if (instance == null)
            {
                instance = Instantiate(modelPrefab, visualContainer);
            }

            instance.name = "CustomMonsterModel";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            SanitizeCustomMonsterInstance(instance);

            leftEye = null;
            rightEye = null;
            CacheRendererColors(visualContainer);
            return;
        }

        // Boyutu orantıla — prosedürel yedek model %55 küçültülmüş (köşede sıkıştırmasın)
        visualContainer.localScale = ComputeCompensatedVisualScale(0.55f);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material bodyMat = new Material(shader) { color = bodyColor };
        Material eyeMat = new Material(shader) { color = eyeColor };
        Material hornMat = new Material(shader) { color = hornColor };
        Material teethMat = new Material(shader) { color = teethColor };

        // 1. Ana Canavar Gövdesi (Tombul ve heybetli canavar vücudu)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "MonsterBody";
        body.transform.SetParent(visualContainer);
        body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        body.transform.localScale = new Vector3(1.3f, 1.1f, 1.2f);
        StripCollider(body);
        body.GetComponent<Renderer>().material = bodyMat;

        // 2. Canavar Sırt Dikenleri (Spikes)
        for (int i = 0; i < 3; i++)
        {
            GameObject spike = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spike.name = $"Spike_{i}";
            spike.transform.SetParent(visualContainer);
            spike.transform.localPosition = new Vector3(0f, 1.15f - i * 0.2f, -0.45f - i * 0.15f);
            spike.transform.localScale = new Vector3(0.18f, 0.35f, 0.18f);
            spike.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
            StripCollider(spike);
            spike.GetComponent<Renderer>().material = hornMat;
        }

        // 3. Sivri Canavar Boynuzları (Horns)
        CreateHorn(visualContainer, new Vector3(-0.45f, 1.4f, 0.2f), new Vector3(20f, -25f, -25f), hornMat);
        CreateHorn(visualContainer, new Vector3(0.45f, 1.4f, 0.2f), new Vector3(20f, 25f, 25f), hornMat);

        // 4. Parlayan Kırmızı Gözler (Eyes)
        GameObject lEye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lEye.name = "LeftEye";
        leftEye = lEye.transform;
        leftEye.SetParent(visualContainer);
        leftEye.localPosition = new Vector3(-0.32f, 0.9f, 0.52f);
        leftEye.localScale = new Vector3(0.24f, 0.24f, 0.15f);
        StripCollider(lEye);
        lEye.GetComponent<Renderer>().material = eyeMat;

        GameObject rEye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rEye.name = "RightEye";
        rightEye = rEye.transform;
        rightEye.SetParent(visualContainer);
        rightEye.localPosition = new Vector3(0.32f, 0.9f, 0.52f);
        rightEye.localScale = new Vector3(0.24f, 0.24f, 0.15f);
        StripCollider(rEye);
        rEye.GetComponent<Renderer>().material = eyeMat;

        // 5. Korkunç Canavar Ağzı ve Sivri Dişler (Mouth & Fangs)
        GameObject mouth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mouth.name = "Mouth";
        mouth.transform.SetParent(visualContainer);
        mouth.transform.localPosition = new Vector3(0f, 0.52f, 0.56f);
        mouth.transform.localScale = new Vector3(0.6f, 0.14f, 0.1f);
        StripCollider(mouth);
        mouth.GetComponent<Renderer>().material = hornMat;

        // Üst dişler
        CreateFang(mouth.transform, new Vector3(-0.35f, -0.6f, 0.1f), teethMat);
        CreateFang(mouth.transform, new Vector3(0.35f, -0.6f, 0.1f), teethMat);

        // 6. Pençeli Kollar / Yan Dikenler
        CreateArm(visualContainer, new Vector3(-0.75f, 0.65f, 0.2f), Quaternion.Euler(15f, 0f, 35f), bodyMat);
        CreateArm(visualContainer, new Vector3(0.75f, 0.65f, 0.2f), Quaternion.Euler(15f, 0f, -35f), bodyMat);

        // Renderers önbelleğe al
        CacheRendererColors(visualContainer);
    }

    private void CreateHorn(Transform parent, Vector3 localPos, Vector3 rot, Material mat)
    {
        GameObject horn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        horn.name = "Horn";
        horn.transform.SetParent(parent);
        horn.transform.localPosition = localPos;
        horn.transform.localScale = new Vector3(0.16f, 0.4f, 0.16f);
        horn.transform.localRotation = Quaternion.Euler(rot);
        StripCollider(horn);
        horn.GetComponent<Renderer>().material = mat;
    }

    private void CreateFang(Transform parent, Vector3 localPos, Material mat)
    {
        GameObject fang = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        fang.name = "Fang";
        fang.transform.SetParent(parent);
        fang.transform.localPosition = localPos;
        fang.transform.localScale = new Vector3(0.2f, 0.5f, 0.2f);
        fang.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        StripCollider(fang);
        fang.GetComponent<Renderer>().material = mat;
    }

    private void CreateArm(Transform parent, Vector3 localPos, Quaternion rot, Material mat)
    {
        GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        arm.name = "Arm";
        arm.transform.SetParent(parent);
        arm.transform.localPosition = localPos;
        arm.transform.localScale = new Vector3(0.25f, 0.45f, 0.25f);
        arm.transform.localRotation = rot;
        StripCollider(arm);
        arm.GetComponent<Renderer>().material = mat;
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
        if (!Application.isPlaying) return;

        if (M10Round.Stopped || Time.timeScale <= 0f || Map10Finish.IsLevelFinished)
        {
            if (rb != null) rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }

        if (biteTimer > 0f) biteTimer -= Time.deltaTime;
        if (footstepTimer > 0f) footstepTimer -= Time.deltaTime;

        float dist = Vector3.Distance(transform.position, playerTransform.position);

        // Tetiklenme (Agro) kontrolü
        if (!isAggro && dist <= detectRadius)
        {
            isAggro = true;
            Debug.Log($"[Map10Enemy] Canavar tetiklendi! Oyuncuyu kovalıyor.");

            if (Time.time - lastScreamTime >= 6f)
            {
                lastScreamTime = Time.time;
                M10AudioManager.EnsureInstance().PlayMonsterScreaming(enemyAudio);
            }

            // Bobber varsa kapat ki hareket edebilsin
            Map10Bobber bobber = GetComponent<Map10Bobber>();
            if (bobber != null) bobber.enabled = false;

            // Spinner varsa kapat ki yüzünü dönebilsin
            Map10Spinner spinner = GetComponent<Map10Spinner>();
            if (spinner != null) spinner.enabled = false;
        }
        else if (isAggro && dist > loseRadius)
        {
            isAggro = false; // Oyuncu çok uzaklaşınca kovalamayı bırakır
        }

        // Oyuncuyu kovalama
        if (isAggro)
        {
            ChasePlayer();
        }

        // Vurulma parıltısı sayacı
        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            if (hitFlashTimer <= 0f)
            {
                ResetColor();
            }
        }
    }

    private void ChasePlayer()
    {
        Vector3 targetPos = playerTransform.position;
        targetPos.y = transform.position.y; // Y ekseninde eğilmesin

        Vector3 moveDir = (targetPos - transform.position).normalized;
        float currentDist = Vector3.Distance(transform.position, targetPos);

        // Oyuncuya doğru dön
        if (moveDir != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // Oyuncunun dibindeyse (0.95m) ezmemek için durur (oyuncu rahatça zıplayıp aşabilir)
        if (currentDist > 0.95f)
        {
            if (rb != null)
            {
                Vector3 vel = moveDir * moveSpeed;
                vel.y = rb.linearVelocity.y;
                rb.linearVelocity = vel;
            }
            else
            {
                transform.position += moveDir * moveSpeed * Time.deltaTime;
            }

            // Canavar yaklaşırken ayak sesi (M10monster_footstep)
            if (currentDist <= 14f && footstepTimer <= 0f)
            {
                footstepTimer = 0.48f;
                M10AudioManager.EnsureInstance().PlayMonsterFootstep(enemyAudio);
            }
        }
        else
        {
            if (rb != null)
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
        }

        // Canavar oyuncunun dibine gelip vurduğunda / ısırdığında (M10monster_bite)
        float verticalDiff = Mathf.Abs(transform.position.y - playerTransform.position.y);
        if (currentDist <= 1.35f && verticalDiff < 1.2f)
        {
            TryBitePlayer();
        }

        // Yürürken hafif canavar salınımı (waddle)
        if (visualContainer != null)
        {
            float waddle = Mathf.Sin(Time.time * 10f) * 8f;
            visualContainer.localRotation = Quaternion.Euler(0f, 0f, waddle);
        }
    }

    private void TryBitePlayer()
    {
        if (biteTimer > 0f || M10Round.Stopped) return;

        biteTimer = 1.6f;
        M10AudioManager.EnsureInstance().PlayMonsterBite(enemyAudio);
        if (Map10CameraFollow.Instance != null)
        {
            Map10CameraFollow.Instance.Shake(0.22f, 0.25f);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!Application.isPlaying) return;
        if (collision.gameObject.CompareTag("Player"))
        {
            isAggro = true;
            TryBitePlayer();
        }
    }

    /// <summary>
    /// Mandalina mermisi çarpınca hasar alır
    /// </summary>
    public void TakeDamage(int damage, Vector3 hitPoint)
    {
        if (isDead) return;

        currentHealth -= damage;
        if (M10Round.Instance != null) M10Round.Instance.AddPoints(1);

        Debug.Log($"[Map10Enemy] Canavar mandalinayla vuruldu! Kalan Can: {currentHealth}/{maxHealth}");

        // Vurulunca anında oyuncuya agro olur
        isAggro = true;

        // Hafif geriye itilme (knockback)
        if (rb != null && playerTransform != null)
        {
            Vector3 pushDir = (transform.position - playerTransform.position).normalized;
            pushDir.y = 0.2f;
            rb.AddForce(pushDir * 4f, ForceMode.Impulse);
        }

        // Vurulma flaşı (kırmızı/beyaz parlama)
        FlashColor(Color.white);

        // Canı bitti mi? (4-5 vuruş)
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void SanitizeCustomMonsterInstance(GameObject instance)
    {
        if (instance == null) return;

        // Alt objelerde varsa collider/rigidbody/kamera/ışık/audio listener kaldır
        foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
        {
            if (col == null) continue;
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }
        foreach (Rigidbody childRb in instance.GetComponentsInChildren<Rigidbody>(true))
        {
            if (childRb == null) continue;
            if (Application.isPlaying) Destroy(childRb);
            else DestroyImmediate(childRb);
        }
        foreach (AudioListener al in instance.GetComponentsInChildren<AudioListener>(true))
        {
            if (al == null) continue;
            if (Application.isPlaying) Destroy(al);
            else DestroyImmediate(al);
        }
        foreach (Component comp in instance.GetComponentsInChildren<Component>(true))
        {
            if (comp == null) continue;
            string tName = comp.GetType().Name;
            if (tName == "UniversalAdditionalCameraData" || tName == "UniversalAdditionalLightData")
            {
                if (Application.isPlaying) Destroy(comp);
                else DestroyImmediate(comp);
            }
        }
        foreach (Camera cam in instance.GetComponentsInChildren<Camera>(true))
        {
            if (cam == null) continue;
            cam.enabled = false;
            if (Application.isPlaying) Destroy(cam);
            else DestroyImmediate(cam);
        }
        foreach (Light l in instance.GetComponentsInChildren<Light>(true))
        {
            if (l == null) continue;
            l.enabled = false;
            if (Application.isPlaying) Destroy(l);
            else DestroyImmediate(l);
        }

        // Performans: 27 canavarda gölge, probe ve motion vector yükünü kapat
        foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

            if (r is SkinnedMeshRenderer smr)
            {
                smr.quality = SkinQuality.Bone2;
                smr.updateWhenOffscreen = false;
                smr.skinnedMotionVectors = false;
            }
        }
    }

    private void CacheRendererColors(Transform root)
    {
        originalBodyColor = bodyColor;
        if (root == null)
        {
            bodyRenderers = null;
            originalRendererColors = null;
            return;
        }

        Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
        var filtered = new System.Collections.Generic.List<Renderer>(all.Length);
        var colors = new System.Collections.Generic.List<Color>(all.Length);

        for (int i = 0; i < all.Length; i++)
        {
            Renderer r = all[i];
            if (r == null || r is ParticleSystemRenderer) continue;
            if (r.gameObject.name.ToLowerInvariant().Contains("eye_out")) continue;

            Material sharedMat = r.sharedMaterial;
            Color c = Color.white;
            if (sharedMat != null)
            {
                if (sharedMat.HasProperty("_BaseColor"))
                    c = sharedMat.GetColor("_BaseColor");
                else if (sharedMat.HasProperty("_Color"))
                    c = sharedMat.color;
            }

            filtered.Add(r);
            colors.Add(c);
        }

        bodyRenderers = filtered.ToArray();
        originalRendererColors = colors.ToArray();
    }

    private static void SetMaterialColor(Material mat, Color color)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", color);
        }
        if (mat.HasProperty("_Color"))
        {
            mat.color = color;
        }
    }

    private void FlashColor(Color color)
    {
        if (bodyRenderers == null) return;
        hitFlashTimer = 0.15f;

        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            if (bodyRenderers[i] != null && bodyRenderers[i].material != null)
            {
                SetMaterialColor(bodyRenderers[i].material, color);
            }
        }
    }

    private void ResetColor()
    {
        if (bodyRenderers == null) return;
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            if (bodyRenderers[i] != null && bodyRenderers[i].material != null)
            {
                Color restore = (originalRendererColors != null && i < originalRendererColors.Length)
                    ? originalRendererColors[i]
                    : originalBodyColor;
                SetMaterialColor(bodyRenderers[i].material, restore);
            }
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (M10Round.Instance != null) M10Round.Instance.AddPoints(5);
        M10ScorePopup.Spawn(transform.position + Vector3.up * 1.35f, "+5", new Color(1f, 0.85f, 0.15f), 28);


        Debug.Log("[Map10Enemy] 💀 Canavar yenildi ve öldü!");

        // Ölüm parçalanma efekti (mandalina ile patlayan canavar parçacıkları)
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material deathMat = new Material(shader) { color = bodyColor };

        for (int i = 0; i < 10; i++)
        {
            GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            chunk.name = "MonsterChunk";
            chunk.transform.position = transform.position + Random.insideUnitSphere * 0.4f;
            chunk.transform.localScale = Vector3.one * Random.Range(0.15f, 0.3f);

            Collider c = chunk.GetComponent<Collider>();
            if (c != null) Destroy(c);

            chunk.GetComponent<Renderer>().material = deathMat;

            Rigidbody cRb = chunk.AddComponent<Rigidbody>();
            cRb.mass = 0.1f;
            cRb.linearVelocity = (Random.onUnitSphere + Vector3.up * 1.2f) * Random.Range(3f, 6f);

            Destroy(chunk, 1.2f);
        }

        Destroy(gameObject);
    }

    private static GUIStyle healthLabelStyle;

    void OnGUI()
    {
        // Tetiklenmiş canavarın üzerinde can barı (5 bölmeli) göster
        if (Application.isPlaying && !M10Round.Stopped && !Map10Finish.IsLevelFinished && isAggro && currentHealth > 0 && Camera.main != null)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.8f);

            if (screenPos.z > 0)
            {
                float barWidth = 90f;
                float barHeight = 12f;
                float x = screenPos.x - barWidth / 2f;
                float y = Screen.height - screenPos.y;

                // Arka plan kutusu
                GUI.Box(new Rect(x - 2, y - 2, barWidth + 4, barHeight + 4), "");

                // Doluluk oranı (her kare Texture2D üretmeden beyaz doku üzerinden çiz)
                float healthPercent = (float)currentHealth / maxHealth;
                Color prevColor = GUI.color;
                GUI.color = Color.Lerp(Color.red, Color.green, healthPercent);
                GUI.DrawTexture(new Rect(x, y, barWidth * healthPercent, barHeight), Texture2D.whiteTexture);
                GUI.color = prevColor;

                // Yazı
                if (healthLabelStyle == null)
                {
                    healthLabelStyle = new GUIStyle
                    {
                        fontSize = 11,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter
                    };
                    healthLabelStyle.normal.textColor = Color.white;
                }
                GUI.Label(new Rect(x, y - 1, barWidth, barHeight), $"{currentHealth}/{maxHealth}", healthLabelStyle);
            }
        }
    }
}
