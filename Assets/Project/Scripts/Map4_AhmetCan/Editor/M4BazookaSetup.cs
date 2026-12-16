using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Map4 · Portakal bazukası: bazukayı oyuncunun kafasına (Head) omuzda duracak şekilde bağlar, fırlatıcıyı, portakal
// mermisini, sıçrama efektini ve canavar canlarını kurar. Tekrar çalıştırılabilir.
//   Canlar (tasarım dökümanı, Seviye 4): Diken Böceği 9, Gölge Yarasa 12, Orman Tilkisi 18.
//   Hasar bölgeye göre: kafa 6 (+ 0.5 sn sersemletme), gövde 3, kol/bacak 2.
// Bazuka "Silah" katmanındadır ve ayrı bir silah kamerası (URP Overlay) çizer: duvara girmiş görünmez.
// Oyuncunun fiziği de burada düzeltilir: sürtünmesiz malzeme (yere inince duraksamasın) ve zıplama ayarları.
public static class M4BazookaSetup
{
    private const string Dir = "Assets/Map4ACM/Bazuka/";
    private const string SoundDir = "Assets/Map4ACM/Audio/W11_Sesler/Bazuka/";
    private const string MixerPath = "Assets/Map4ACM/Audio/M4_GameMixer.mixer";
    private const string WeaponLayer = "Silah";
    private const string PlayerMaterial = "Assets/Map4ACM/PM_M4Player.physicMaterial";

    // Omuzda bazuka: arka kabza gözün sağ altında, namlu ileri. (Head'e göre yerel)
    private static readonly Vector3 HoldPosition = new Vector3(0.2f, -0.17f, 0.28f);
    private static readonly Vector3 HoldRotation = new Vector3(2f, -4f, 0f);

    [MenuItem("Tools/Map4/Bazukayı Kur")]
    public static void Run()
    {
        if (!AssetDatabase.IsValidFolder(Dir.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/Map4ACM", "Bazuka");
        GameObject bazookaPrefab = PortakalBazukaSetup.BuildPrefab();
        AudioMixerGroup sfx = M4Week10Setup.FindGroup(AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath), "SFX");

        GameObject player = GameObject.Find("Player");
        M4FirstPersonLook look = player != null ? player.GetComponent<M4FirstPersonLook>() : null;
        Transform head = look != null ? (Transform)new SerializedObject(look).FindProperty("head").objectReferenceValue : null;
        if (head == null) { Debug.LogError("[Map4 Bazuka] Player ya da Head bulunamadı."); return; }

        // a. bazuka kafada (kamera bakışıyla birlikte döner)
        Transform old = head.Find("Bazuka");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        GameObject bazooka = (GameObject)PrefabUtility.InstantiatePrefab(bazookaPrefab, head);
        bazooka.name = "Bazuka";
        Undo.RegisterCreatedObjectUndo(bazooka, "Bazuka");
        bazooka.transform.localPosition = HoldPosition;
        bazooka.transform.localRotation = Quaternion.Euler(HoldRotation);
        bazooka.transform.localScale = Vector3.one;
        Transform muzzle = Find(bazooka.transform, "Muzzle_Transform");
        Transform[] chamber = Enumerable.Range(1, 4).Select(i => Find(bazooka.transform, "Chamber_Orange_0" + i)).ToArray();
        GameObject muzzleOrange = Find(bazooka.transform, "Projectile_Orange").gameObject;
        int layer = EnsureLayer(WeaponLayer);
        foreach (Transform t in bazooka.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        SetupWeaponCamera(layer);
        AddShadowCopy(bazooka.transform);

        // b. mermi ve sıçrama
        ParticleSystem splat = EnsureSplat();
        M4OrangeProjectile projectile = EnsureProjectile(bazooka.transform, splat, sfx);

        // c. fırlatıcı ve sesi
        AudioSource speaker = ChildSource(player.transform, "BazukaSesi", sfx);
        M4OrangeLauncher launcher = Ensure<M4OrangeLauncher>(player);
        SerializedObject so = new SerializedObject(launcher);
        so.FindProperty("bazooka").objectReferenceValue = bazooka.transform;
        so.FindProperty("muzzle").objectReferenceValue = muzzle;
        SerializedProperty ch = so.FindProperty("chamber");
        ch.arraySize = chamber.Length;
        for (int i = 0; i < chamber.Length; i++) ch.GetArrayElementAtIndex(i).objectReferenceValue = chamber[i];
        so.FindProperty("muzzleOrange").objectReferenceValue = muzzleOrange;
        so.FindProperty("projectilePrefab").objectReferenceValue = projectile;
        so.FindProperty("source").objectReferenceValue = speaker;
        so.FindProperty("fireSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundDir + "firlat.wav");
        so.FindProperty("emptySound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundDir + "bos.wav");
        so.ApplyModifiedProperties();

        // d. karakterin elleri kabzalarda (gölgede görünür)
        Transform body = player.transform.Find("Visual/Karakter");
        if (body != null)
        {
            M4BazookaHold hold = Ensure<M4BazookaHold>(body.gameObject);
            SerializedObject h = new SerializedObject(hold);
            h.FindProperty("rightGrip").objectReferenceValue = Find(bazooka.transform, "Grip_Primary_Transform");
            h.FindProperty("leftGrip").objectReferenceValue = Find(bazooka.transform, "Grip_Support_Transform");
            h.ApplyModifiedProperties();
        }

        // d2. fizik: sürtünmesiz oyuncu (inişte ve duvara sürtünürken durmasın), zıplamanın kamera noktası
        PhysicsMaterial frictionless = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(PlayerMaterial);
        if (frictionless != null)
        {
            frictionless.dynamicFriction = 0f;
            frictionless.staticFriction = 0f;
            frictionless.frictionCombine = PhysicsMaterialCombine.Minimum;   // Zemin sürtünmeli olsa da 0 kazanır
            frictionless.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(frictionless);
            foreach (Collider c in player.GetComponents<Collider>())
            {
                Undo.RecordObject(c, "Sürtünmesiz");
                c.sharedMaterial = frictionless;
            }
        }
        M4PlayerJump jump = player.GetComponent<M4PlayerJump>();
        if (jump != null)
        {
            SerializedObject j = new SerializedObject(jump);
            j.FindProperty("head").objectReferenceValue = head;
            j.FindProperty("jumpHeight").floatValue = 1.5f;                     // kasa ve varillerin (≤ 1.2 m) üstüne çıkılır
            j.FindProperty("groundLayers").intValue = ~((1 << layer) | (1 << LayerMask.NameToLayer("Ignore Raycast")));
            j.ApplyModifiedProperties();
        }

        // e. canavar canları
        int monsters = 0;
        foreach (M4MonsterAI ai in Object.FindObjectsByType<M4MonsterAI>(FindObjectsInactive.Include))
        {
            M4MonsterHealth health = Ensure<M4MonsterHealth>(ai.gameObject);
            Ensure<M4Hitboxes>(ai.gameObject);                              // kafa / gövde / kol-bacak bölgeleri (oyun başında kurulur)
            SerializedObject hs = new SerializedObject(health);
            hs.FindProperty("maxHealth").intValue = HealthOf(ai.name);
            hs.FindProperty("popupPrefab").objectReferenceValue = new SerializedObject(ai).FindProperty("popupPrefab").objectReferenceValue;
            hs.ApplyModifiedProperties();
            monsters++;
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[Map4 Bazuka] Bazuka omuzda, " + monsters + " canavarın canı kuruldu. Ctrl+S ile kaydet.");
    }

    // Ana kamera Silah katmanını çizmediği için bazukanın gölgesi de düşmez. Bazukanın içine, varsayılan katmanda
    // yalnızca gölge çizen bir kopyası konur: geri tepmeyle birlikte hareket eder, oyuncu onu görmez ama gölgesi yere düşer.
    private static void AddShadowCopy(Transform bazooka)
    {
        GameObject copy = new GameObject("Golge");
        copy.transform.SetParent(bazooka, false);
        foreach (MeshRenderer src in bazooka.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (src.transform.IsChildOf(copy.transform) || src.sharedMaterial == null || src.sharedMaterial.renderQueue >= 3000) continue;   // şeffaf hazne gölge düşürmez
            GameObject part = new GameObject(src.name);
            part.transform.SetParent(copy.transform, false);
            part.transform.position = src.transform.position;
            part.transform.rotation = src.transform.rotation;
            part.transform.localScale = src.transform.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
            MeshRenderer r = part.AddComponent<MeshRenderer>();
            r.sharedMaterials = src.sharedMaterials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            r.receiveShadows = false;
        }
        foreach (Transform t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
    }

    // Proje katmanlarında "Silah" yoksa en sondaki boş yuvaya (31'den geriye) ekler.
    private static int EnsureLayer(string name)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0) return existing;
        SerializedObject tags = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/TagManager.asset"));
        SerializedProperty layers = tags.FindProperty("layers");
        for (int i = 31; i >= 8; i--)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(slot.stringValue)) continue;
            slot.stringValue = name;
            tags.ApplyModifiedProperties();
            return i;
        }
        Debug.LogError("[Map4 Bazuka] Boş katman kalmamış.");
        return 0;
    }

    // Ana kamera Silah katmanını çizmez; çocuğu olan silah kamerası yalnızca onu, ana görüntünün üstüne çizer.
    private static void SetupWeaponCamera(int layer)
    {
        Camera main = Camera.main;
        if (main == null) { Debug.LogError("[Map4 Bazuka] Main Camera yok."); return; }
        Undo.RecordObject(main, "Silah kamerası");
        main.cullingMask &= ~(1 << layer);

        Transform t = main.transform.Find("SilahKamerasi");
        if (t == null)
        {
            t = new GameObject("SilahKamerasi").transform;
            Undo.RegisterCreatedObjectUndo(t.gameObject, "Silah kamerası");
            t.SetParent(main.transform, false);
        }
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.identity;
        Camera cam = t.GetComponent<Camera>();
        if (cam == null) cam = t.gameObject.AddComponent<Camera>();
        cam.cullingMask = 1 << layer;
        cam.clearFlags = CameraClearFlags.Depth;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 5f;
        cam.fieldOfView = main.fieldOfView;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderType = CameraRenderType.Overlay;
        data.renderShadows = false;
        var mainData = main.GetUniversalAdditionalCameraData();
        if (!mainData.cameraStack.Contains(cam)) mainData.cameraStack.Add(cam);
        EditorUtility.SetDirty(mainData);
        if (t.GetComponent<M4WeaponCamera>() == null) t.gameObject.AddComponent<M4WeaponCamera>();
    }

    // Canavarın türü sahnedeki adından: DikenBocegi_*, GolgeYarasa_*, OrmanTilkisi_* (Seviye 4 canları).
    private static int HealthOf(string name)
    {
        if (name.StartsWith("DikenBocegi")) return 9;
        if (name.StartsWith("GolgeYarasa")) return 12;
        return 18;
    }

    // Fırlatılan portakal: 0.2 m çaplı (tasarım dökümanı), bazukanın kendi portakal modeliyle.
    private static M4OrangeProjectile EnsureProjectile(Transform bazooka, ParticleSystem splat, AudioMixerGroup sfx)
    {
        string path = Dir + "M4_PortakalMermi.prefab";
        MeshFilter source = Find(bazooka, "Muzzle_Orange_Mesh").GetComponent<MeshFilter>();
        GameObject go = new GameObject("M4_PortakalMermi");
        GameObject visual = new GameObject("Portakal");
        visual.transform.SetParent(go.transform, false);
        float size = source.sharedMesh.bounds.size.x;
        visual.transform.localScale = Vector3.one * (0.2f / size);
        visual.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        visual.AddComponent<MeshRenderer>().sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;

        SphereCollider col = go.AddComponent<SphereCollider>();
        col.radius = 0.1f;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.2f;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;   // hızlı portakal ince duvardan geçmesin
        M4OrangeProjectile p = go.AddComponent<M4OrangeProjectile>();
        SerializedObject so = new SerializedObject(p);
        so.FindProperty("splatPrefab").objectReferenceValue = splat;
        SerializedProperty clips = so.FindProperty("splatSounds");
        string[] files = { "ezilme_01.wav", "ezilme_02.wav", "ezilme_03.wav" };
        clips.arraySize = files.Length;
        for (int i = 0; i < files.Length; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundDir + files[i]);
        so.FindProperty("output").objectReferenceValue = sfx;
        so.FindProperty("headSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundDir + "kafa.wav");
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<M4OrangeProjectile>();
    }

    // Portakal suyu sıçraması: turuncu damlalar dağılıp yere düşer.
    private static ParticleSystem EnsureSplat()
    {
        string matPath = Dir + "M4_PortakalSuyu.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.SetColor("_BaseColor", new Color(1f, 0.55f, 0.08f));
        EditorUtility.SetDirty(mat);

        GameObject go = new GameObject("M4_PortakalSicrama");
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.3f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.5f, 0.05f), new Color(1f, 0.75f, 0.2f));
        main.gravityModifier = 1.2f;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, Dir + "M4_PortakalSicrama.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<ParticleSystem>();
    }

    private static AudioSource ChildSource(Transform parent, string name, AudioMixerGroup output)
    {
        Transform child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(child.gameObject, "Ses");
            child.SetParent(parent, false);
        }
        AudioSource src = child.GetComponent<AudioSource>();
        if (src == null) src = child.gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.outputAudioMixerGroup = output;
        return src;
    }

    // Unity bileşenlerinde null birleştirme işleci güvenilmez (editördeki "sahte null"): açık kontrol
    private static T Ensure<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }

    private static Transform Find(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
}
