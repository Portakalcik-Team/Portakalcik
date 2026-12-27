using UnityEngine;

// PLAYER'a ekle (M1PlayerTrigger ile aynı objede). 3. şahıs kamerada (V tuşu) görünen basit figür. Varsayılan: NOEL BABA
// (kırmızı ceket, beyaz sakal, kırmızı şapka, kemer, çizme). Kapatırsan düz insan figürü olur. Parçalar:
// vücut, kafa, saç, gözler, kollar, bacaklar. Sağ elinde SEÇİLİ MEYVE durur (1 / 2 / 3 tuşuyla değişir, bitince kaybolur).
// Yürürken kol ve bacaklar sallanır, fırlatırken sağ kol savrulur. Model, kodla ilkel şekillerden kurulur: ayrıca model gerekmez.
public class M1PlayerBody : MonoBehaviour
{
    [Header("Hazır model (Noel Baba asset)")]
    [SerializeField] private GameObject modelPrefab;  // boşsa aşağıdaki kodla kurulan figür kullanılır
    [SerializeField] private float modelYaw = 0f;     // model ters bakıyorsa 180 yaz

    [Header("Hareket hissi")]
    [SerializeField] private float turnSpeed = 10f;       // yürüdüğü yöne dönme hızı
    [SerializeField] private float walkRefSpeed = 3.5f;   // Walk animasyonunun doğal hızına denk gelen oyuncu hızı
    [SerializeField] private float leanAngle = 7f;        // koşarken öne eğilme (derece)

    [Header("Kodla kurulan figür (Model Prefab boşken)")]
    [SerializeField] private bool santaStyle = true;   // Noel Baba. Kapalıysa aşağıdaki renklerle düz insan
    [SerializeField] private Color shirtColor = new Color(1f, 0.45f, 0.7f);   // sadece Santa Style kapalıyken
    [SerializeField] private Color pantsColor = new Color(0.2f, 0.25f, 0.5f);
    [SerializeField] private Color skinColor = new Color(1f, 0.8f, 0.65f);
    [SerializeField] private Color hairColor = new Color(0.25f, 0.15f, 0.1f);

    // meyve renkleri M1PlayerThrow ile aynı: mandalina, portakal, limon
    static readonly Color[] FruitColors =
    {
        new Color(1f, 0.65f, 0.1f),
        new Color(1f, 0.4f, 0f),
        new Color(1f, 0.92f, 0.1f)
    };

    const float ThrowTime = 0.25f;
    const float HoldAngle = -70f;      // sağ kol öne kalkık: elde meyve görünür

    Transform root, armL, armR, legL, legR, fruit;
    Material fruitMat;
    M1PlayerTrigger inv;
    Rigidbody rb;
    Collider col;
    float phase, throwTimer, throwTotal, bodyYaw, smoothSpeed;

    // hazır model (Noel Baba asset) için
    Animator modelAnim;
    Transform handR, upperArmR;
    readonly System.Collections.Generic.List<string> speedFloats = new System.Collections.Generic.List<string>();
    readonly System.Collections.Generic.List<string> moveBools = new System.Collections.Generic.List<string>();
    int idleHash, walkHash, runHash;
    string lastState = "";

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        inv = GetComponent<M1PlayerTrigger>();

        // Player'ın kendi kapsülü (varsa) görünmesin: yerine insan figürü gelir
        var mr = GetComponent<Renderer>();
        if (mr != null) mr.enabled = false;

        Build();
    }

    // M1PlayerThrow fırlatınca çağırır
    public void Threw()
    {
        throwTimer = throwTotal = (modelAnim != null) ? 0.5f : ThrowTime;
    }

    // Boyu 1.8 birim olan figür: ayak y=0, kafa tepesi y=1.8
    void Build()
    {
        if (modelPrefab != null) { BuildModel(); return; }

        bool S = santaStyle;   // Noel Baba: iri, göbekli. Kapalıysa ince düz insan

        // Noel Baba açıkken Inspector'daki renkler yerine bunlar kullanılır
        Color coat  = S ? new Color(0.80f, 0.08f, 0.10f) : shirtColor;
        Color pants = S ? new Color(0.72f, 0.06f, 0.09f) : pantsColor;
        Color glove = S ? Color.white : skinColor;
        Color boot  = S ? new Color(0.08f, 0.07f, 0.07f) : pantsColor;
        Color white = Color.white;

        // Player'ın çocuğu DEĞİL: Player'ın ölçeği figürü bozmasın. LateUpdate peşinden gider
        root = new GameObject("PlayerBody").transform;

        // gövde, kafa, gözler
        Part(PrimitiveType.Cube, root, new Vector3(0f, 1.15f, 0f), S ? new Vector3(0.72f, 0.70f, 0.44f) : new Vector3(0.5f, 0.7f, 0.28f), coat);
        float h = S ? 0.36f : 0.30f;                                   // kafa çapı
        Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.65f, 0f), Vector3.one * h, skinColor);
        float ex = S ? 0.085f : 0.07f, ez = S ? 0.155f : 0.13f;
        Part(PrimitiveType.Sphere, root, new Vector3(-ex, 1.675f, ez), Vector3.one * 0.05f, Color.black);   // gözler (yüz öne bakar)
        Part(PrimitiveType.Sphere, root, new Vector3(ex, 1.675f, ez), Vector3.one * 0.05f, Color.black);

        if (S)
        {
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.10f, 0.05f), new Vector3(1.00f, 0.56f, 0.50f), coat);        // koca göbek
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.00f, 0.03f), new Vector3(0.96f, 0.08f, 0.60f), Color.black);   // kemer
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.00f, 0.34f), new Vector3(0.14f, 0.11f, 0.04f), new Color(1f, 0.82f, 0.2f)); // toka
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.50f, 0f), new Vector3(0.74f, 0.06f, 0.46f), white);             // beyaz yaka
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.82f, 0f), new Vector3(0.90f, 0.07f, 0.55f), white);             // beyaz etek kenarı

            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.68f, -0.03f), new Vector3(0.40f, 0.18f, 0.36f), white);       // beyaz saç
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.58f, 0.12f), new Vector3(0.34f, 0.34f, 0.26f), white);        // gür sakal
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.65f, 0.17f), new Vector3(0.26f, 0.07f, 0.10f), white);        // bıyık
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.675f, 0.18f), Vector3.one * 0.06f, new Color(1f, 0.6f, 0.55f)); // burun

            // Şapka: kırmızı tepe, beyaz bant, geriye sarkan uç ve ponpon
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.80f, -0.02f), new Vector3(0.42f, 0.28f, 0.42f), coat);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 1.73f, 0f), new Vector3(0.43f, 0.03f, 0.43f), white);
            var tail = Part(PrimitiveType.Capsule, root, new Vector3(0f, 1.90f, -0.14f), new Vector3(0.11f, 0.18f, 0.11f), coat);
            tail.localRotation = Quaternion.Euler(-60f, 0f, 0f);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.99f, -0.30f), Vector3.one * 0.13f, white);
        }
        else
        {
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.73f, -0.01f), new Vector3(0.32f, 0.2f, 0.32f), hairColor); // saç
        }

        float armX = S ? 0.44f : 0.33f, armT = S ? 0.20f : 0.14f, handT = S ? 0.17f : 0.13f;
        armL = Pivot("ArmL", root, new Vector3(-armX, 1.45f, 0f));
        Part(PrimitiveType.Capsule, armL, new Vector3(0f, -0.28f, 0f), new Vector3(armT, 0.3f, armT), coat);
        Part(PrimitiveType.Sphere, armL, new Vector3(0f, -0.6f, 0f), Vector3.one * handT, glove);

        armR = Pivot("ArmR", root, new Vector3(armX, 1.45f, 0f));
        Part(PrimitiveType.Capsule, armR, new Vector3(0f, -0.28f, 0f), new Vector3(armT, 0.3f, armT), coat);
        Part(PrimitiveType.Sphere, armR, new Vector3(0f, -0.6f, 0f), Vector3.one * handT, glove);
        fruit = Part(PrimitiveType.Sphere, armR, new Vector3(0f, -0.68f, 0.02f), new Vector3(0.24f, 0.24f, 0.24f), FruitColors[0]);   // elde meyve
        fruitMat = fruit.GetComponent<Renderer>().material;

        float legX = S ? 0.16f : 0.13f, legT = S ? 0.22f : 0.17f;
        legL = Pivot("LegL", root, new Vector3(-legX, 0.8f, 0f));
        Part(PrimitiveType.Capsule, legL, new Vector3(0f, -0.4f, 0f), new Vector3(legT, 0.4f, legT), pants);
        Part(PrimitiveType.Cube, legL, new Vector3(0f, -0.74f, 0.03f), new Vector3(legT + 0.04f, 0.14f, 0.30f), boot);          // çizme
        legR = Pivot("LegR", root, new Vector3(legX, 0.8f, 0f));
        Part(PrimitiveType.Capsule, legR, new Vector3(0f, -0.4f, 0f), new Vector3(legT, 0.4f, legT), pants);
        Part(PrimitiveType.Cube, legR, new Vector3(0f, -0.74f, 0.03f), new Vector3(legT + 0.04f, 0.14f, 0.30f), boot);

        root.gameObject.SetActive(false);   // 1. şahısta görünmez
    }

    // Hazır model: boyu 1.8'e, ayakları yere oturtulur. Elde seçili meyve yine görünür
    void BuildModel()
    {
        root = new GameObject("PlayerBody").transform;     // dünya orijininde kurulur

        var m = Instantiate(modelPrefab, root);
        m.transform.localPosition = Vector3.zero;
        m.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);

        foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);                       // çarpışma yapmasın
        foreach (var a in m.GetComponentsInChildren<Animator>()) a.applyRootMotion = false;        // yerinden kaymasın

        var renderers = m.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float k = 1.8f / Mathf.Max(b.size.y, 0.01f);
            m.transform.localScale = m.transform.localScale * k;
            m.transform.localPosition = new Vector3(0f, -b.min.y * k, 0f);
        }

        // Elde meyve: sağ elin hizasında, biraz önde
        fruit = Part(PrimitiveType.Sphere, root, new Vector3(0.38f, 1.0f, 0.32f), new Vector3(0.24f, 0.24f, 0.24f), FruitColors[0]);
        fruitMat = fruit.GetComponent<Renderer>().material;

        modelAnim = m.GetComponentInChildren<Animator>();
        if (modelAnim != null) SetupModelAnim();

        root.gameObject.SetActive(false);
    }

    // Santa_Claus_Animator'ın parametrelerini adına göre tanır; sağ el kemiğini bulur (Humanoid rig ise)
    void SetupModelAnim()
    {
        modelAnim.applyRootMotion = false;
        modelAnim.updateMode = AnimatorUpdateMode.Normal;

        foreach (var prm in modelAnim.parameters)
        {
            string n = prm.name.ToLower();
            Debug.Log("[M1PlayerBody] Animator parametresi: " + prm.name + " (" + prm.type + ")");
            bool movey = n.Contains("speed") || n.Contains("move") || n.Contains("walk") || n.Contains("run") || n.Contains("vel");
            if (prm.type == AnimatorControllerParameterType.Float && movey) speedFloats.Add(prm.name);
            if (prm.type == AnimatorControllerParameterType.Bool && movey) moveBools.Add(prm.name);
        }

        idleHash = Animator.StringToHash("Idle");
        walkHash = Animator.StringToHash("Walk");
        runHash = Animator.StringToHash("Run");

        if (modelAnim.isHuman)
        {
            handR = modelAnim.GetBoneTransform(HumanBodyBones.RightHand);
            upperArmR = modelAnim.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }
        else Debug.LogWarning("[M1PlayerBody] Model Humanoid değil: fbx > Rig > Animation Type = Humanoid yapıp Apply'a bas. Yoksa el ve kol savurma çalışmaz.");

        // meyve sağ elde dursun
        if (handR != null)
        {
            fruit.SetParent(handR, false);
            fruit.localPosition = Vector3.zero;
        }
    }

    // Hazır modelde: yürüme/koşma animasyonu + fırlatırken sağ kol savrulur
    void DriveModel(float speed)
    {
        speed = smoothSpeed;
        bool moving = speed > 0.3f;

        // animasyon hızı yürüme hızına uyar: ayaklar yerde kaymasın
        modelAnim.speed = moving ? Mathf.Clamp(speed / Mathf.Max(walkRefSpeed, 0.1f), 0.7f, 1.6f) : 1f;

        foreach (var n in speedFloats) modelAnim.SetFloat(n, speed, 0.1f, Time.deltaTime);
        foreach (var n in moveBools) modelAnim.SetBool(n, moving);

        // parametre yoksa durum adlarıyla (Idle / Walk / Run) geçiş yap
        if (speedFloats.Count == 0 && moveBools.Count == 0)
        {
            int target = !moving ? idleHash : (speed > 4f ? runHash : walkHash);
            string name = !moving ? "Idle" : (speed > 4f ? "Run" : "Walk");
            if (name != lastState && modelAnim.HasState(0, target))
            {
                modelAnim.CrossFadeInFixedTime(target, 0.15f);
                lastState = name;
            }
        }

        // meyve boyutu: el kemiğinin ölçeği ne olursa olsun yaklaşık 18 cm
        if (handR != null)
        {
            float ls = Mathf.Max(handR.lossyScale.x, 0.0001f);
            fruit.localScale = Vector3.one * (0.18f * root.localScale.x / ls);
        }

        // fırlatma: kol önce geri, sonra ileri-yukarı savrulur, sonra iner (animasyonun ÜSTÜNE biner)
        if (throwTimer > 0f && upperArmR != null)
        {
            throwTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(throwTimer / Mathf.Max(throwTotal, 0.01f));
            float a;
            if (t < 0.3f) a = Mathf.Lerp(0f, 40f, t / 0.3f);                 // geri al
            else if (t < 0.6f) a = Mathf.Lerp(40f, -110f, (t - 0.3f) / 0.3f);  // ileri fırlat
            else a = Mathf.Lerp(-110f, 0f, (t - 0.6f) / 0.4f);               // geri in
            upperArmR.rotation = Quaternion.AngleAxis(a, root.right) * upperArmR.rotation;
        }
        else if (throwTimer > 0f) throwTimer -= Time.deltaTime;
    }

    Transform Pivot(string pivotName, Transform parent, Vector3 localPos)
    {
        var t = new GameObject(pivotName).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }

    Transform Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
    {
        var g = GameObject.CreatePrimitive(type);
        var pc = g.GetComponent<Collider>();
        if (pc != null) Destroy(pc);                // çarpışma yapmasın: kamera ve yürüyüş bozulmasın
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = localScale;
        g.GetComponent<Renderer>().material.color = color;
        return g.transform;
    }

    void LateUpdate()
    {
        bool show = M1FirstPersonCamera.ThirdPerson;
        if (root.gameObject.activeSelf != show)
        {
            if (show) { bodyYaw = M1FirstPersonCamera.Yaw; smoothSpeed = 0f; }
            root.gameObject.SetActive(show);
        }
        if (!show) return;

        // Player'ın collider'ına göre boy ve ayak yüksekliği
        float bottom = col != null ? col.bounds.min.y : transform.position.y - 1f;
        float height = col != null ? col.bounds.size.y : 2f;
        root.localScale = Vector3.one * (height / 1.8f);
        root.position = new Vector3(transform.position.x, bottom, transform.position.z);

        // yatay hız (yumuşatılmış: animasyon ani geçiş yapmasın)
        Vector3 hv = Vector3.zero;
        if (rb != null && !M1PlayerTrigger.Stopped) { hv = rb.linearVelocity; hv.y = 0f; }
        smoothSpeed = Mathf.Lerp(smoothSpeed, hv.magnitude, 1f - Mathf.Exp(-10f * Time.deltaTime));

        // yürürken gittiği yöne döner, dururken ya da fırlatırken kameranın baktığı yöne
        float targetYaw = M1FirstPersonCamera.Yaw;
        if (hv.magnitude > 0.5f && throwTimer <= 0f) targetYaw = Mathf.Atan2(hv.x, hv.z) * Mathf.Rad2Deg;
        bodyYaw = Mathf.LerpAngle(bodyYaw, targetYaw, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

        // hızla orantılı hafif öne eğilme
        float lean = leanAngle * Mathf.Clamp01(smoothSpeed / 6f);
        root.rotation = Quaternion.Euler(lean, bodyYaw, 0f);

        if (legL != null && legR != null && armL != null && armR != null)   // basit figürde: yürüme animasyonu
        {
        // yürüme hızı: yatay hız
        float speed = 0f;
        if (rb != null && !M1PlayerTrigger.Stopped)
        {
            Vector3 v = rb.linearVelocity;
            v.y = 0f;
            speed = v.magnitude;
        }
        phase += speed * 2f * Time.deltaTime;
        float amp = Mathf.Clamp01(speed / 5f);
        float swing = Mathf.Sin(phase);

        legL.localRotation = Quaternion.Euler(swing * 40f * amp, 0f, 0f);
        legR.localRotation = Quaternion.Euler(-swing * 40f * amp, 0f, 0f);
        armL.localRotation = Quaternion.Euler(-swing * 35f * amp, 0f, 0f);

        // sağ kol: öne kalkık, fırlatırken ileri savrulur
        float armAngle = HoldAngle + swing * 6f * amp;
        if (throwTimer > 0f)
        {
            throwTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(throwTimer / ThrowTime);
            armAngle -= Mathf.Sin(t * Mathf.PI) * 50f;
        }
        armR.localRotation = Quaternion.Euler(armAngle, 0f, 0f);
        }
        else if (modelAnim != null)   // hazır model
        {
            float sp = 0f;
            if (rb != null && !M1PlayerTrigger.Stopped)
            {
                Vector3 v = rb.linearVelocity; v.y = 0f; sp = v.magnitude;
            }
            DriveModel(sp);
        }

        // elde seçili meyve: yoksa (sayısı 0) görünmez
        if (inv != null)
        {
            int type = Mathf.Clamp(inv.selectedFruit, 0, 2);
            fruit.gameObject.SetActive(inv.GetFruit(type) > 0);
            fruitMat.color = FruitColors[type];
        }
    }

    void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }
}
