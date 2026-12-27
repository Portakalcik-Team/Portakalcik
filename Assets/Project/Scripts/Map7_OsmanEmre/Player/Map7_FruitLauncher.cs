using UnityEngine;
using UnityEngine.InputSystem;

// "Meyve Silahı" (Dr. Doom Narenciye Tabancası / Topu):
//  - Oyuncunun zırhlı sağ elinde tuttuğu silahtır; Portakal, Mandalina ve Limon doğrudan silahın namlusundan çıkar!
//  - Sol tık: ateş et (basılı tutarsan güç şarj olur ve çok daha hızlı fırlatır)
//  - 1 / 2 / 3 veya fare tekerleği: Limon / Mandalina / Portakal mermisi seç (seçili meyve silahın üst haznesinde görünür)
//  - Limon: düşmanı 3 sn dondurur, Mandalina: hafif ve hızlı, Portakal: ağır vurur (2 hasar; Altın Portakal tek atar)
public class Map7_FruitLauncher : MonoBehaviour
{
    [SerializeField] private float minSpeed = 12f;       // hızlı tek tık atış hızı
    [SerializeField] private float maxSpeed = 25f;       // tam şarjlı güçlü atış hızı
    [SerializeField] private float chargeTime = 0.9f;    // tam şarj süresi (sn)
    [SerializeField] private float arc = 0.05f;          // namludan düz-hafif kavisli çıkış eğimi

    private Map7_FruitBag bag;
    private Map7_ThirdPersonCamera camScript;
    private Transform cam;

    private Map7_FruitType selected = Map7_FruitType.Limon;
    private bool charging = false;
    private float charge = 0f;      // 0..1
    private float kick = 0f;        // atış anındaki silah geri tepme (recoil) animasyonu
    private float emptyTimer = 0f;
    private float walkBobPhase = 0f;
    private float jumpPulse = 0f;   // W09: zıplama anında First Person silah tepkisi
    private Rigidbody playerRb;

    private Transform handModel, viewModel;
    private Transform handFruit, viewFruit;
    private Transform handMuzzle, viewMuzzle;
    private Renderer handFruitR, viewFruitR;
    private Renderer handMuzzleGlowR, viewMuzzleGlowR;
    private Vector3 handBasePos, viewBasePos;
    private Quaternion handBaseRot, viewBaseRot;

    public void OnJump()
    {
        jumpPulse = 1f;
    }

    void Start()
    {
        bag = GetComponent<Map7_FruitBag>();
        playerRb = GetComponent<Rigidbody>();
        BuildHandModel();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (cam == null)
        {
            Camera c = Camera.main;
            if (c != null)
            {
                cam = c.transform;
                camScript = c.GetComponent<Map7_ThirdPersonCamera>();
                BuildViewModel(cam);
                if (camScript != null) camScript.InvalidateBodyRenderers();
            }
        }

        HandleSelection();
        HandleFire();
        UpdateModels();

        if (kick > 0f) kick = Mathf.Max(0f, kick - Time.deltaTime * 6.5f);
        if (jumpPulse > 0f) jumpPulse = Mathf.Max(0f, jumpPulse - Time.deltaTime * 3f);
        if (emptyTimer > 0f) emptyTimer -= Time.deltaTime;
    }

    // ---------- Girdi ----------

    void HandleSelection()
    {
        if (Map7_Session.Design)
        {
            selected = Map7_FruitType.Portakal;
            return;
        }
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) selected = Map7_FruitType.Limon;
            if (Keyboard.current.digit2Key.wasPressedThisFrame) selected = Map7_FruitType.Mandalina;
            if (Keyboard.current.digit3Key.wasPressedThisFrame) selected = Map7_FruitType.Portakal;
        }
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (scroll > 0.1f) selected = (Map7_FruitType)(((int)selected + 1) % 3);
            else if (scroll < -0.1f) selected = (Map7_FruitType)(((int)selected + 2) % 3);
        }
    }

    void HandleFire()
    {
        if (Mouse.current == null) return;
        bool locked = Cursor.lockState == CursorLockMode.Locked;

        // Tasarım dökümanı 2.1: tek meyve Portakal, sol tıkla anında ateş (~15 m/s, 3 hasar, ıskalanan kaybolur)
        if (Map7_Session.Design)
        {
            charging = false;
            charge = 0f;
            if (!Map7_Level.IsRunning || !locked) return;
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (Map7_Session.Oranges > 0) FireDesignOrange();
                else emptyTimer = 1.2f;
            }
            return;
        }

        if (bag == null) return;

        if (!charging && locked && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (bag.Count(selected) > 0) { charging = true; charge = 0f; }
            else emptyTimer = 1.2f;
        }

        if (charging)
        {
            charge = Mathf.Clamp01(charge + Time.deltaTime / chargeTime);
            if (Mouse.current.leftButton.wasReleasedThisFrame || !locked)
            {
                Fire();
                charging = false;
                charge = 0f;
            }
        }
    }

    void Fire()
    {
        if (cam == null || !bag.Use(selected, 1)) return;

        bool fp = camScript == null || camScript.IsFirstPerson;

        // Nişangâhın baktığı hedef noktayı bul (oyuncunun kendi collider'larını yok say)
        Vector3 aimPoint = cam.position + cam.forward * 45f;
        RaycastHit[] hits = Physics.RaycastAll(cam.position, cam.forward, 65f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (RaycastHit h in hits)
        {
            if (h.transform.IsChildOf(transform)) continue;
            if (h.distance < best) { best = h.distance; aimPoint = h.point; }
        }

        // Çıkış noktası: doğrudan silahın namlu ucu (MuzzlePoint)!
        Vector3 muzzle;
        if (fp && viewMuzzle != null)
        {
            muzzle = viewMuzzle.position + cam.forward * 0.06f;
        }
        else if (handMuzzle != null)
        {
            muzzle = handMuzzle.position + transform.forward * 0.08f;
        }
        else
        {
            muzzle = cam.position + cam.forward * 0.85f + cam.right * 0.25f - cam.up * 0.18f;
        }

        // Hedef çok yakındaysa namludan kameraya doğru ters dönmesin
        Vector3 toAim = aimPoint - muzzle;
        if (Vector3.Dot(toAim, cam.forward) < 0.25f)
            toAim = cam.forward * 20f;

        Vector3 dir = (toAim.normalized + Vector3.up * arc).normalized;

        float speed = Mathf.Lerp(minSpeed, maxSpeed, charge);
        if (selected == Map7_FruitType.Mandalina) speed *= 1.15f;   // hafif ve hızlı mermi
        if (selected == Map7_FruitType.Portakal) speed *= 0.92f;    // ağır top mermisi

        // Portakal sıkarken çantada Altın Portakal varsa o ateşlenir (tek atışta düşmanı devirir)
        bool golden = false;
        if (selected == Map7_FruitType.Portakal)
        {
            Map7_Score sc = GetComponent<Map7_Score>();
            if (sc != null) golden = sc.UseGolden();
        }

        Map7_ThrownFruit.Spawn(selected, muzzle, dir * speed, gameObject, golden);
        Map7_AudioManager.PlayThrow();
        kick = 1f;
    }

    void FireDesignOrange()
    {
        if (cam == null || !Map7_Session.UseOrange()) return;

        bool fp = camScript == null || camScript.IsFirstPerson;

        Vector3 aimPoint = cam.position + cam.forward * 45f;
        RaycastHit[] hits = Physics.RaycastAll(cam.position, cam.forward, 65f, ~0, QueryTriggerInteraction.Collide);
        float best = float.MaxValue;
        foreach (RaycastHit h in hits)
        {
            if (h.transform.IsChildOf(transform)) continue;
            if (h.collider.isTrigger && h.collider.GetComponentInParent<Map7_Monster>() == null) continue;
            if (h.distance < best) { best = h.distance; aimPoint = h.point; }
        }

        Vector3 muzzle;
        if (fp && viewMuzzle != null)
            muzzle = viewMuzzle.position + cam.forward * 0.06f;
        else if (handMuzzle != null)
            muzzle = handMuzzle.position + transform.forward * 0.08f;
        else
            muzzle = cam.position + cam.forward * 0.85f + cam.right * 0.25f - cam.up * 0.18f;

        Vector3 toAim = aimPoint - muzzle;
        if (Vector3.Dot(toAim, cam.forward) < 0.25f)
            toAim = cam.forward * 20f;

        Vector3 dir = (toAim.normalized + Vector3.up * 0.025f).normalized;
        Map7_OrangeShot.Spawn(muzzle, dir, transform);
        Map7_AudioManager.PlayThrow();
        kick = 1f;
    }

    // ---------- Silah Modelleri (3D Sağ El & First-Person Zırhlı El + Silah) ----------

    void BuildHandModel()
    {
        // 3D karakter görünümü (Scene View & CM_Overview): Dr. Doom'un sağ eline (ArmR) silahı yerleştir
        Transform arm = null;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == "ArmR") { arm = t; break; }

        Transform root = new GameObject("Map7_FruitGun_Hand").transform;
        if (arm != null)
        {
            root.SetParent(arm, false);
            root.localPosition = new Vector3(0f, -0.44f, 0.12f);
            root.localRotation = Quaternion.identity;
        }
        else
        {
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0.45f, 0.05f, 0.3f);
        }
        root.localScale = Vector3.one * 0.78f;

        BuildGun(root, false, out handFruit, out handMuzzle, out handMuzzleGlowR);
        handFruitR = handFruit.GetComponent<Renderer>();
        handModel = root;
        handBasePos = root.localPosition;
        handBaseRot = root.localRotation;
    }

    void BuildViewModel(Transform camTransform)
    {
        // Eski model varsa temizle
        Transform old = camTransform.Find("Map7_FruitGun_View");
        if (old != null) Destroy(old.gameObject);

        // First-Person: sağ altta Dr. Doom'un zırhlı önkolu + eli ve namlusu nişangâha bakan Meyve Silahı
        Transform root = new GameObject("Map7_FruitGun_View").transform;
        root.SetParent(camTransform, false);
        root.localPosition = new Vector3(0.30f, -0.27f, 0.48f);
        root.localRotation = Quaternion.Euler(-2f, -4.5f, 0f);
        root.localScale = Vector3.one * 0.88f;

        BuildGun(root, true, out viewFruit, out viewMuzzle, out viewMuzzleGlowR);
        viewFruitR = viewFruit.GetComponent<Renderer>();
        viewModel = root;
        viewBasePos = root.localPosition;
        viewBaseRot = root.localRotation;

        // Kameraya bağlı First-Person silah modeli sahneye ters gölge düşürmesin
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Dr. Doom temalı Narenciye Silahı (Blaster / Cannon):
    // Zırhlı el & kabza + tetik korkuluğu + üst şeffaf/açık meyve mermi yuvası + geniş çelik namlu + parlayan namlu ağzı
    void BuildGun(Transform root, bool includeFirstPersonArm, out Transform fruit, out Transform muzzlePoint, out Renderer muzzleGlowR)
    {
        Color steel = new Color(0.52f, 0.56f, 0.62f);
        Color darkSteel = new Color(0.18f, 0.20f, 0.24f);
        Color boreBlack = new Color(0.03f, 0.03f, 0.04f);
        Color doomGreen = new Color(0.06f, 0.29f, 0.14f);
        Color gold = new Color(0.95f, 0.76f, 0.20f);
        Color arcaneGlow = new Color(0.25f, 1.0f, 0.48f);

        // 1) First-Person'da silahı kavrayan Dr. Doom zırhlı kol ve eldiven
        if (includeFirstPersonArm)
        {
            Transform sleeve = Part(PrimitiveType.Cylinder, "DoomSleeve", new Vector3(0.11f, -0.23f, -0.25f), new Vector3(0.135f, 0.22f, 0.135f), doomGreen, root);
            sleeve.localRotation = Quaternion.Euler(58f, -18f, 12f);

            Transform vambrace = Part(PrimitiveType.Cylinder, "ForearmArmor", new Vector3(0.055f, -0.16f, -0.13f), new Vector3(0.145f, 0.13f, 0.145f), steel, root, true);
            vambrace.localRotation = Quaternion.Euler(58f, -18f, 12f);

            Transform cuff = Part(PrimitiveType.Cylinder, "GoldWristCuff", new Vector3(0.018f, -0.11f, -0.045f), new Vector3(0.152f, 0.018f, 0.152f), gold, root, true);
            cuff.localRotation = Quaternion.Euler(58f, -18f, 12f);

            Part(PrimitiveType.Sphere, "GauntletGripHand", new Vector3(0f, -0.085f, -0.005f), new Vector3(0.135f, 0.125f, 0.155f), darkSteel, root, true);

            Transform thumb = Part(PrimitiveType.Capsule, "GauntletThumb", new Vector3(-0.058f, -0.035f, 0.025f), new Vector3(0.045f, 0.055f, 0.045f), steel, root, true);
            thumb.localRotation = Quaternion.Euler(38f, 18f, 24f);
        }

        // 2) Kabza (Pistol Grip), Altın Kabza Tabanı ve Tetik
        Transform grip = Part(PrimitiveType.Cube, "PistolGrip", new Vector3(0f, -0.11f, -0.02f), new Vector3(0.074f, 0.20f, 0.102f), doomGreen, root);
        grip.localRotation = Quaternion.Euler(-18f, 0f, 0f);

        Transform gripPanel = Part(PrimitiveType.Cube, "GripArmorPanel", new Vector3(0f, -0.11f, -0.02f), new Vector3(0.080f, 0.14f, 0.072f), darkSteel, root, true);
        gripPanel.localRotation = Quaternion.Euler(-18f, 0f, 0f);

        Transform pommel = Part(PrimitiveType.Cube, "GripGoldPommel", new Vector3(0f, -0.205f, -0.052f), new Vector3(0.084f, 0.026f, 0.112f), gold, root, true);
        pommel.localRotation = Quaternion.Euler(-18f, 0f, 0f);

        Part(PrimitiveType.Cube, "TriggerGuard", new Vector3(0f, -0.052f, 0.088f), new Vector3(0.026f, 0.062f, 0.115f), darkSteel, root, true);
        Transform trigger = Part(PrimitiveType.Cube, "Trigger", new Vector3(0f, -0.042f, 0.078f), new Vector3(0.016f, 0.048f, 0.022f), gold, root, true);
        trigger.localRotation = Quaternion.Euler(24f, 0f, 0f);

        // 3) Ana Gövde (Receiver), Zümrüt Yan Plakalar ve Gez (Rear Sight)
        Part(PrimitiveType.Cube, "Receiver", new Vector3(0f, 0.038f, 0.13f), new Vector3(0.118f, 0.125f, 0.36f), steel, root, true);
        Part(PrimitiveType.Cube, "SidePlateL", new Vector3(-0.061f, 0.035f, 0.11f), new Vector3(0.012f, 0.082f, 0.28f), doomGreen, root);
        Part(PrimitiveType.Cube, "SidePlateR", new Vector3(0.061f, 0.035f, 0.11f), new Vector3(0.012f, 0.082f, 0.28f), doomGreen, root);

        Transform hammer = Part(PrimitiveType.Cylinder, "RearCore", new Vector3(0f, 0.055f, -0.055f), new Vector3(0.075f, 0.022f, 0.075f), darkSteel, root, true);
        hammer.localRotation = Quaternion.Euler(90f, 0f, 0f);

        Part(PrimitiveType.Cube, "RearSightL", new Vector3(-0.034f, 0.112f, -0.02f), new Vector3(0.018f, 0.030f, 0.032f), gold, root, true);
        Part(PrimitiveType.Cube, "RearSightR", new Vector3(0.034f, 0.112f, -0.02f), new Vector3(0.018f, 0.030f, 0.032f), gold, root, true);

        // 4) Üst Mermi Haznesi (Seçili Limon / Mandalina / Portakal silahın üst yuvasında görünür!)
        Part(PrimitiveType.Cylinder, "AmmoChamberBase", new Vector3(0f, 0.102f, 0.17f), new Vector3(0.135f, 0.014f, 0.165f), darkSteel, root, true);
        Part(PrimitiveType.Cube, "ChamberClawL", new Vector3(-0.068f, 0.132f, 0.17f), new Vector3(0.014f, 0.055f, 0.09f), gold, root, true);
        Part(PrimitiveType.Cube, "ChamberClawR", new Vector3(0.068f, 0.132f, 0.17f), new Vector3(0.014f, 0.055f, 0.09f), gold, root, true);

        fruit = Part(PrimitiveType.Sphere, "LoadedFruit", new Vector3(0f, 0.148f, 0.17f), Vector3.one * 0.14f, Color.white, root);
        fruit.GetComponent<Renderer>().sharedMaterial = Map7_ThrownFruit.FruitMaterial(selected);

        // 5) Geniş Meyve Namlusu (Barrel), Arpacık (Front Sight) ve Parlayan Namlu Ağzı (Muzzle)
        Part(PrimitiveType.Cube, "UnderBarrel", new Vector3(0f, -0.004f, 0.42f), new Vector3(0.086f, 0.062f, 0.27f), darkSteel, root, true);

        Transform barrel = Part(PrimitiveType.Cylinder, "CannonBarrel", new Vector3(0f, 0.055f, 0.48f), new Vector3(0.136f, 0.20f, 0.136f), steel, root, true);
        barrel.localRotation = Quaternion.Euler(90f, 0f, 0f);

        Part(PrimitiveType.Cube, "BarrelTopRib", new Vector3(0f, 0.126f, 0.47f), new Vector3(0.034f, 0.020f, 0.35f), darkSteel, root, true);
        Part(PrimitiveType.Cube, "FrontSightGlow", new Vector3(0f, 0.144f, 0.635f), new Vector3(0.016f, 0.026f, 0.024f), arcaneGlow, root, false, true);

        Transform muzzleCrown = Part(PrimitiveType.Cylinder, "GoldMuzzleCrown", new Vector3(0f, 0.055f, 0.68f), new Vector3(0.156f, 0.022f, 0.156f), gold, root, true);
        muzzleCrown.localRotation = Quaternion.Euler(90f, 0f, 0f);

        Transform muzzleGlow = Part(PrimitiveType.Cylinder, "MuzzleEnergyRing", new Vector3(0f, 0.055f, 0.698f), new Vector3(0.146f, 0.009f, 0.146f), arcaneGlow, root, false, true);
        muzzleGlow.localRotation = Quaternion.Euler(90f, 0f, 0f);
        muzzleGlowR = muzzleGlow.GetComponent<Renderer>();
        muzzleGlowR.sharedMaterial = new Material(muzzleGlowR.sharedMaterial);

        Transform bore = Part(PrimitiveType.Cylinder, "BarrelInnerBore", new Vector3(0f, 0.055f, 0.703f), new Vector3(0.114f, 0.007f, 0.114f), boreBlack, root);
        bore.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Meyvelerin tam namlu ağzından fırladığı nokta
        GameObject mp = new GameObject("MuzzlePoint");
        mp.transform.SetParent(root, false);
        mp.transform.localPosition = new Vector3(0f, 0.055f, 0.76f);
        muzzlePoint = mp.transform;
    }

    Transform Part(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, Transform parent, bool metallic = false, bool emissive = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;

        Material mat = Map7_ThrownFruit.MakeMaterial(color);
        if (metallic)
        {
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.78f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.72f);
        }
        if (emissive)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 2.4f);
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    void UpdateModels()
    {
        bool fp = camScript == null || camScript.IsFirstPerson;
        if (viewModel != null) viewModel.gameObject.SetActive(fp);
        // 3D eldeki silah hem Scene View'da hem CM_Overview'da görünür (FP kamerada ThirdPersonCamera otomatik ShadowsOnly yapar)
        if (handModel != null) handModel.gameObject.SetActive(true);

        // Silahın üst haznesindeki yüklü meyve seçime göre değişir; mermi bittiyse yuva boş kalır
        bool loaded = Map7_Session.Design
            ? Map7_Session.Oranges > 0
            : (bag != null && bag.Count(selected) > 0);
        ApplyFruit(handFruit, handFruitR, loaded);
        ApplyFruit(viewFruit, viewFruitR, loaded);

        // Şarj titremesi + ateş anında gerçek silah geri tepmesi (arkaya ve hafif yukarı recoil)
        float pull = charging ? charge : 0f;
        float vib = pull > 0.05f ? Mathf.Sin(Time.time * 48f) * 0.0025f * pull : 0f;
        Vector3 recoilOffset = new Vector3(vib, 0.026f * kick, -0.032f * pull - 0.115f * kick);
        float recoilPitch = -5f * pull - 17f * kick;   // ateş edince namlu yukarı şahlanıp yerine oturur

        // Namlu ağzı halkası şarj olurken veya ateş anında seçili meyve renginde parlar
        UpdateMuzzleGlow(viewMuzzleGlowR, pull, kick);
        UpdateMuzzleGlow(handMuzzleGlowR, pull, kick);

        if (handModel != null)
        {
            handModel.localPosition = handBasePos + recoilOffset * 0.7f;
            handModel.localRotation = handBaseRot * Quaternion.Euler(recoilPitch, 0f, 0f);
        }

        if (viewModel != null)
        {
            // W09 First-Person silah hissi: dururken nefes alma, yürürken salınma, zıplarken yaylanma
            float speed = 0f;
            if (playerRb != null)
            {
                Vector3 v = playerRb.linearVelocity;
                v.y = 0f;
                speed = v.magnitude;
            }
            Vector3 motionOffset = Vector3.zero;
            float roll = 0f;
            if (speed > 0.5f)
            {
                walkBobPhase += Time.deltaTime * (5f + speed * 1.3f);
                motionOffset = new Vector3(
                    Mathf.Cos(walkBobPhase * 0.5f) * 0.016f,
                    Mathf.Abs(Mathf.Sin(walkBobPhase)) * 0.020f - 0.01f,
                    0f);
                roll = Mathf.Cos(walkBobPhase * 0.5f) * 2.5f;
            }
            else
            {
                motionOffset = new Vector3(0f, Mathf.Sin(Time.time * 2.4f) * 0.007f, 0f);
            }
            if (jumpPulse > 0f)
                motionOffset.y += Mathf.Sin(jumpPulse * Mathf.PI) * 0.04f;

            viewModel.localPosition = viewBasePos + recoilOffset + motionOffset;
            viewModel.localRotation = viewBaseRot * Quaternion.Euler(recoilPitch - jumpPulse * 10f, 0f, roll);
        }
    }

    void ApplyFruit(Transform fruit, Renderer r, bool loaded)
    {
        if (fruit == null || r == null) return;
        fruit.gameObject.SetActive(loaded);
        if (!loaded) return;
        r.sharedMaterial = Map7_ThrownFruit.FruitMaterial(selected);
        float pulse = charging ? (1f + charge * 0.15f) : 1f;
        fruit.localScale = Map7_ThrownFruit.FruitScale(selected) * (0.58f * pulse);
    }

    void UpdateMuzzleGlow(Renderer glowR, float pull, float recoilKick)
    {
        if (glowR == null || glowR.sharedMaterial == null) return;
        Color baseCol = (pull > 0.01f || recoilKick > 0.05f)
            ? Map7_ThrownFruit.FruitColor(selected)
            : new Color(0.25f, 1.0f, 0.48f);
        float intensity = 1.8f + pull * 2.5f + recoilKick * 4.5f;
        Material m = glowR.sharedMaterial;
        m.color = baseCol;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", baseCol * intensity);
    }

    // ---------- Ekran Yazıları (Nişangâh & Mermi Seçimi) ----------

    void OnGUI()
    {
        if (Time.timeScale == 0f) return;

        // Artı (+) silah nişangâhı
        float cx = Screen.width / 2f, cy = Screen.height / 2f;
        GUI.color = new Color(0.45f, 1f, 0.62f, 0.9f);
        GUI.DrawTexture(new Rect(cx - 7, cy - 1, 5, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx + 2, cy - 1, 5, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1, cy - 7, 2, 5), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1, cy + 2, 2, 5), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (Map7_Session.Design)
        {
            if (emptyTimer > 0f && Map7_Level.IsRunning)
            {
                GUIStyle emptyStyle = new GUIStyle(GUI.skin.label);
                emptyStyle.fontSize = 20;
                emptyStyle.fontStyle = FontStyle.Bold;
                emptyStyle.alignment = TextAnchor.MiddleCenter;
                emptyStyle.normal.textColor = new Color(1f, 0.55f, 0.2f);
                GUI.Label(new Rect(0, cy + 44f, Screen.width, 32f), "Portakal kalmadı! Ağaçlardan [E] basılı tutarak topla.", emptyStyle);
            }
            return;
        }

        // Güçlü atış şarj çubuğu
        if (charging)
        {
            float w = 160f, h = 10f;
            float x = cx - w / 2f, y = cy + 36f;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), Texture2D.whiteTexture);
            GUI.color = Color.Lerp(new Color(0.3f, 1f, 0.55f), new Color(1f, 0.45f, 0.1f), charge);
            GUI.DrawTexture(new Rect(x, y, w * charge, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        if (bag == null) return;

        // Alt orta: seçili meyve mermisi ve adetler
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 18;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;

        string[] names = { "Limon", "Mandalina", "Portakal" };
        float slotW = 160f;
        float startX = cx - slotW * 1.5f;
        float by = Screen.height - 70f;
        for (int i = 0; i < 3; i++)
        {
            Map7_FruitType t = (Map7_FruitType)i;
            Rect r = new Rect(startX + i * slotW, by, slotW - 8f, 34f);
            GUI.color = (t == selected) ? new Color(0f, 0f, 0f, 0.78f) : new Color(0f, 0f, 0f, 0.42f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            style.normal.textColor = (t == selected) ? Map7_ThrownFruit.FruitColor(t) : new Color(1f, 1f, 1f, 0.7f);
            GUI.Label(r, (i + 1) + "  " + names[i] + "  x" + bag.Count(t), style);
        }

        GUIStyle hint = new GUIStyle(GUI.skin.label);
        hint.fontSize = 13;
        hint.alignment = TextAnchor.MiddleCenter;
        hint.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
        GUI.Label(new Rect(0, by + 36f, Screen.width, 22f),
            "Meyve Silahı: sol tık ateş (basılı tut: güçlü atış)  |  1/2/3 veya tekerlek: mermi seç  |  E: topla", hint);

        if (emptyTimer > 0f)
        {
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(0, cy + 56f, Screen.width, 30f), "Silah için çantada " + selected + " kalmadı!", style);
        }
    }
}
