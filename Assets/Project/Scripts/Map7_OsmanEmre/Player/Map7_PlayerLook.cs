using UnityEngine;

// Map 7 oyuncusunu karanlık labirent temasına uygun "Dr. Doom" zırhlı büyücü-hükümdar görünümüyle kurar:
// metalik titanyum zırh ve ikonik demir maske, parlayan gözler, koyu zümrüt yeşili kapüşon + pelerin,
// göğüste altın pelerin tokaları, sol elinde yeşil mistik enerji küresi ve sağ elinde Meyve Silahı.
// W09: Visual alt objesinin pivotu ayak tabanındadır (0, -1, 0); tüm Animator klipleriyle birebir uyumludur.
public class Map7_PlayerLook : MonoBehaviour
{
    private Transform visual;
    private Transform legL, legR, armL, armR;
    private Light lantern;
    private Rigidbody rb;
    private Animator visualAnimator;
    private float seed;
    private float walkPhase;

    void Awake()
    {
        seed = Random.value * 10f;
        rb = GetComponent<Rigidbody>();

        // Visual yoksa, eski merkez pivotluysa veya sol el küresi / Dr. Doom maskesi henüz güncel değilse yeniden kur
        Transform existing = transform.Find("Visual");
        if (existing == null || existing.localPosition.y > -0.5f || existing.Find("DoomMask") == null || existing.Find("ArmL/Lantern") == null)
            Build();
        else
            CacheParts();
    }

    // Editör aracı bunu çağırarak Dr. Doom görünümünü prefab'a gerçek alt objeler olarak kaydeder.
    [ContextMenu("Build Visual")]
    public void Build()
    {
        RuntimeAnimatorController savedController = null;
        Transform old = transform.Find("Visual");
        if (old != null)
        {
            Animator oldAnim = old.GetComponent<Animator>();
            if (oldAnim != null) savedController = oldAnim.runtimeAnimatorController;
            DestroyObj(old.gameObject);
        }

        // Eski capsule görünümünü gizle (collider kalır)
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;

        // W09: Visual pivotu tam ayak tabanında (0, -1, 0)
        GameObject v = new GameObject("Visual");
        visual = v.transform;
        visual.SetParent(transform, false);
        visual.localPosition = new Vector3(0f, -1f, 0f);
        visual.localRotation = Quaternion.identity;
        Vector3 s = transform.lossyScale;
        visual.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

        if (savedController != null)
        {
            Animator a = v.AddComponent<Animator>();
            a.runtimeAnimatorController = savedController;
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        // Dr. Doom renk paleti
        Color steel = new Color(0.54f, 0.57f, 0.62f);         // parlak zırh ve maske çeliği
        Color darkSteel = new Color(0.25f, 0.27f, 0.32f);     // koyu eklem ve zırh gölgesi
        Color doomGreen = new Color(0.06f, 0.28f, 0.14f);     // ikonik koyu zümrüt kapüşon/pelerin/tunik
        Color darkGreen = new Color(0.04f, 0.19f, 0.09f);     // pelerin iç gölgesi
        Color leather = new Color(0.24f, 0.15f, 0.09f);       // kemer
        Color gold = new Color(0.95f, 0.76f, 0.20f);          // göğüsteki altın pelerin tokaları ve kemer tokası
        Color arcaneGlow = new Color(0.25f, 1.0f, 0.48f);     // mistik yeşil Doom enerjisi
        Color eyeGlow = new Color(0.45f, 1.0f, 0.55f);        // maskenin ardındaki parlayan gözler

        // Zırhlı gövde ve yeşil tunik (boy 0..2)
        Part(PrimitiveType.Capsule, "TorsoArmor", new Vector3(0f, 1.0f, 0f), new Vector3(0.60f, 0.40f, 0.46f), steel, visual, true);
        Part(PrimitiveType.Cylinder, "TunicChest", new Vector3(0f, 1.02f, 0f), new Vector3(0.63f, 0.26f, 0.50f), doomGreen, visual);
        Part(PrimitiveType.Cylinder, "TunicSkirt", new Vector3(0f, 0.58f, 0f), new Vector3(0.66f, 0.16f, 0.54f), doomGreen, visual);

        // Kemer ve altın toka
        Part(PrimitiveType.Cube, "Belt", new Vector3(0f, 0.72f, 0f), new Vector3(0.68f, 0.09f, 0.55f), leather, visual);
        Part(PrimitiveType.Cube, "BeltBuckle", new Vector3(0f, 0.72f, 0.28f), new Vector3(0.14f, 0.11f, 0.04f), gold, visual, true);

        // Göğüsteki iki ikonik altın pelerin madalyonu ve arkadan sarkan yeşil pelerin
        Part(PrimitiveType.Cylinder, "ClaspL", new Vector3(-0.18f, 1.24f, 0.24f), new Vector3(0.12f, 0.02f, 0.12f), gold, visual, true)
            .localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "ClaspR", new Vector3(0.18f, 1.24f, 0.24f), new Vector3(0.12f, 0.02f, 0.12f), gold, visual, true)
            .localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "ShoulderCollar", new Vector3(0f, 1.27f, -0.02f), new Vector3(0.76f, 0.05f, 0.58f), doomGreen, visual);
        Transform cape = Part(PrimitiveType.Cube, "Cape", new Vector3(0f, 0.72f, -0.30f), new Vector3(0.76f, 1.08f, 0.06f), darkGreen, visual);
        cape.localRotation = Quaternion.Euler(7f, 0f, 0f);

        // Demir Maske ve Kapüşon (DoomMask)
        Part(PrimitiveType.Sphere, "DoomMask", new Vector3(0f, 1.53f, 0.02f), new Vector3(0.44f, 0.48f, 0.44f), steel, visual, true);
        Part(PrimitiveType.Cube, "MaskBrow", new Vector3(0f, 1.60f, 0.21f), new Vector3(0.32f, 0.05f, 0.10f), darkSteel, visual, true)
            .localRotation = Quaternion.Euler(10f, 0f, 0f);
        Part(PrimitiveType.Cube, "MaskMouthGrille", new Vector3(0f, 1.43f, 0.22f), new Vector3(0.16f, 0.09f, 0.06f), darkSteel, visual, true);
        Part(PrimitiveType.Sphere, "EyeL", new Vector3(-0.09f, 1.55f, 0.21f), new Vector3(0.065f, 0.045f, 0.05f), eyeGlow, visual, false, true);
        Part(PrimitiveType.Sphere, "EyeR", new Vector3(0.09f, 1.55f, 0.21f), new Vector3(0.065f, 0.045f, 0.05f), eyeGlow, visual, false, true);

        // Koyu yeşil sivri kapüşon (maskeyi çevreler)
        Part(PrimitiveType.Sphere, "HoodShell", new Vector3(0f, 1.56f, -0.04f), new Vector3(0.58f, 0.56f, 0.56f), doomGreen, visual);
        Transform hoodPeak = Part(PrimitiveType.Cube, "HoodPeak", new Vector3(0f, 1.76f, 0.08f), new Vector3(0.44f, 0.16f, 0.42f), doomGreen, visual);
        hoodPeak.localRotation = Quaternion.Euler(18f, 45f, 0f);
        Part(PrimitiveType.Cube, "HoodSideL", new Vector3(-0.23f, 1.52f, 0.08f), new Vector3(0.10f, 0.40f, 0.32f), doomGreen, visual);
        Part(PrimitiveType.Cube, "HoodSideR", new Vector3(0.23f, 1.52f, 0.08f), new Vector3(0.10f, 0.40f, 0.32f), doomGreen, visual);

        // Zırhlı bacaklar ve çizmeler (pivot kalçada: LegL / LegR)
        legL = Pivot("LegL", new Vector3(-0.17f, 0.62f, 0f));
        legR = Pivot("LegR", new Vector3(0.17f, 0.62f, 0f));
        foreach (Transform leg in new[] { legL, legR })
        {
            Part(PrimitiveType.Cylinder, "LegArmor", new Vector3(0f, -0.25f, 0f), new Vector3(0.23f, 0.25f, 0.23f), steel, leg, true);
            Part(PrimitiveType.Sphere, "KneeGuard", new Vector3(0f, -0.22f, 0.10f), new Vector3(0.18f, 0.16f, 0.12f), darkSteel, leg, true);
            Part(PrimitiveType.Cube, "Boot", new Vector3(0f, -0.55f, 0.04f), new Vector3(0.25f, 0.15f, 0.35f), darkSteel, leg, true);
        }

        // Zırhlı kollar ve omuzluklar (pivot omuzda: ArmL / ArmR)
        armL = Pivot("ArmL", new Vector3(-0.44f, 1.18f, 0f));
        armR = Pivot("ArmR", new Vector3(0.44f, 1.18f, 0f));
        foreach (Transform arm in new[] { armL, armR })
        {
            Part(PrimitiveType.Sphere, "Pauldron", new Vector3(0f, 0.03f, 0f), new Vector3(0.26f, 0.22f, 0.26f), steel, arm, true);
            Part(PrimitiveType.Capsule, "ArmArmor", new Vector3(0f, -0.22f, 0f), new Vector3(0.17f, 0.22f, 0.17f), steel, arm, true);
            Part(PrimitiveType.Sphere, "Gauntlet", new Vector3(0f, -0.46f, 0f), new Vector3(0.16f, 0.16f, 0.16f), darkSteel, arm, true);
        }

        // Sol elde parlayan yeşil mistik Doom enerji küresi (sağ el Meyve Silahını tutar)
        Transform lan = Pivot("Lantern", new Vector3(-0.1f, 0.48f, 0.12f));
        lan.SetParent(armL, false);
        lan.localPosition = new Vector3(0f, -0.56f, 0.14f);
        Part(PrimitiveType.Cylinder, "OrbRing", Vector3.zero, new Vector3(0.20f, 0.02f, 0.20f), gold, lan, true);
        Part(PrimitiveType.Sphere, "ArcaneOrb", new Vector3(0f, 0.03f, 0f), new Vector3(0.19f, 0.19f, 0.19f), arcaneGlow, lan, false, true);

        Light l = lan.gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.55f, 1.0f, 0.72f);   // yeşil-beyaz mistik aydınlatma (renkleri bozmadan karanlığı yarar)
        l.range = 13.5f;
        l.intensity = 2.8f;
        l.shadows = LightShadows.None;

        CacheParts();
    }

    void CacheParts()
    {
        visual = transform.Find("Visual");
        visualAnimator = visual != null ? visual.GetComponent<Animator>() : null;
        legL = FindPart("LegL"); legR = FindPart("LegR");
        armL = FindPart("ArmL"); armR = FindPart("ArmR");
        Transform lan = FindPart("Lantern");
        lantern = lan != null ? lan.GetComponent<Light>() : null;
    }

    Transform FindPart(string partName)
    {
        if (visual == null) return null;
        foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
            if (t.name == partName) return t;
        return null;
    }

    void Update()
    {
        // Mistik enerji ışığı hafifçe nabız gibi dalgalanır
        if (lantern != null)
            lantern.intensity = 2.8f + Mathf.Sin((Time.time + seed) * 7f) * 0.22f + Mathf.Sin((Time.time + seed) * 19f) * 0.08f;

        // W09: Visual üzerinde Animator Controller aktifse hareketi klipler yapar
        if (visualAnimator != null && visualAnimator.runtimeAnimatorController != null) return;

        float speed = 0f;
        if (rb != null)
        {
            Vector3 v = rb.linearVelocity;
            speed = new Vector3(v.x, 0f, v.z).magnitude;
        }
        float moving = Mathf.Clamp01(speed / 3f);
        walkPhase += speed * 2.2f * Time.deltaTime;
        float swing = Mathf.Sin(walkPhase) * 35f * moving;

        if (legL != null) legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        if (armL != null) armL.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 0f);
        if (armR != null) armR.localRotation = Quaternion.Euler(swing * 0.4f, 0f, 0f);
    }

    // ---------- Yardımcılar ----------

    static void DestroyObj(Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }

    Transform Pivot(string name, Vector3 pos)
    {
        Transform p = new GameObject(name).transform;
        p.SetParent(visual, false);
        p.localPosition = pos;
        return p;
    }

    Transform Part(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, Transform parent, bool metallic = false, bool emissive = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        DestroyObj(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color, metallic, emissive);
        return go.transform;
    }

    Material MakeMaterial(Color color, bool metallic, bool emissive)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            const string dir = "Assets/Project/Art/Map7_Enemies";
            if (!UnityEditor.AssetDatabase.IsValidFolder(dir))
                UnityEditor.AssetDatabase.CreateFolder("Assets/Project/Art", "Map7_Enemies");
            string suffix = (metallic ? "_M" : "") + (emissive ? "_E" : "");
            string path = dir + "/Map7_Doom_" + ColorUtility.ToHtmlStringRGB(color) + suffix + ".mat";
            Material existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Material created = NewMaterial(color, metallic, emissive);
            UnityEditor.AssetDatabase.CreateAsset(created, path);
            return created;
        }
#endif
        return NewMaterial(color, metallic, emissive);
    }

    static Material NewMaterial(Color color, bool metallic, bool emissive)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh);
        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic ? 0.78f : 0.05f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", metallic ? 0.72f : 0.30f);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * 2.2f);
        }
        return m;
    }
}
