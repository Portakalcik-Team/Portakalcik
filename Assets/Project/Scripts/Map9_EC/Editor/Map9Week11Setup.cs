using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Seviye 9 · Hafta 11: NavMesh, devriye gezen ve portakal taşıyanı kovalayan hırsız, üç kapıdan dalgalar
// ve Inspector'da ayarlanan zorluk eğrisi — iki kez çalışsa da bozmaz (her çalışmada NavMesh yeniden pişer)
public static class Map9Week11Setup
{
    private const string MatDir = "Assets/Project/Art/Map9_Materials";
    private const string BaseMatPath = MatDir + "/M9_Canavar.mat";
    private const string EnemyMatPath = MatDir + "/M9_Hirsiz.mat";
    private const string VisorMatPath = MatDir + "/M9_HirsizVizor.mat";
    private const string PrefabPath = "Assets/Project/Art/Prefabs/Map9_EC/M9_Hirsiz.prefab";
    private const string NavDir = "Assets/Scenes/Map_9";
    private const string NavPath = NavDir + "/NavMesh-Map_9.asset";
    private const string AudioDir = "Assets/Project/Art/Map9_Audio";
    private const string MixerPath = AudioDir + "/M9_GameMixer.mixer";

    // labirent 3 m'lik karelerden: hepsi koridor ortası, NavMesh'in üstünde
    private static readonly Vector3[] PatrolPositions =
    {
        new Vector3(-9f, 0f, 9f),    // üst koridor
        new Vector3(-9f, 0f, -9f),   // portakal ağacının yolu
        new Vector3(6f, 0f, -15f),   // çıkışa giden alt koridor
        new Vector3(15f, 0f, 0f)     // sağ koridor
    };
    // başlangıçtan (-15, 15) uzak üç kapı
    private static readonly Vector3[] GatePositions =
    {
        new Vector3(15f, 0f, 15f),   // sağ üst köşe
        new Vector3(9f, 0f, 3f),     // orta-sağ cep
        new Vector3(9f, 0f, -9f)     // sağ alt cep
    };

    [MenuItem("Tools/Map9/Hafta 11 Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_9")
        {
            EditorUtility.DisplayDialog("Hafta 11 Kur", "Play modundan çık ve Map_9 sahnesini aç.", "Tamam");
            return;
        }

        Map9Health player = Object.FindAnyObjectByType<Map9Health>();
        Transform canvas = FindRoot(scene, "Canvas");
        Transform timeText = canvas != null ? canvas.Find("TimeText") : null;
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        AudioClip bell = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/m9_wave_bell.ogg");
        AudioClip alert = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/m9_enemy_alert.ogg");
        if (player == null || timeText == null || mixer == null || bell == null || alert == null)
        {
            EditorUtility.DisplayDialog("Hafta 11 Kur",
                "Player, Canvas/TimeText, M9_GameMixer ya da Hafta 11 sesleri bulunamadı.\nÖnce Hafta 7 ve Hafta 10 kurulumları yapılmış olmalı.", "Tamam");
            return;
        }
        AudioMixerGroup sfx = null;
        foreach (AudioMixerGroup g in mixer.FindMatchingGroups("Master"))
            if (g.name == "SFX") sfx = g;

        Undo.SetCurrentGroupName("Map9 Hafta 11 Kur");
        int undoGroup = Undo.GetCurrentGroup();

        // Adım 3–4: NavMesh — duvarlar, zemin, buz, ağaç gövdeleri. Canavarlar (tetikleyici) ve
        // hareketli şeyler (Rigidbody: oyuncu, portakallar) dahil değil: üstünden/içinden geçilir
        GameObject navGo = FindOrMakeRoot(scene, "NavMesh_09", Vector3.zero);
        Map9NavMesh nav = navGo.GetComponent<Map9NavMesh>();
        if (nav == null) nav = Undo.AddComponent<Map9NavMesh>(navGo);
        nav.SetData(null);   // eski haritayı sahneden indir: yenisi pişsin
        NavMeshData data = Bake(60f);
        SetRef(nav, "data", data);
        nav.SetData(data);   // hemen yükle: aşağıdaki kontroller ve mavi önizleme için

        // Adım 7 ve 14: dört devriye noktası, üç kapı
        Transform[] patrol = MakePoints(scene, "Patrol_09", "PatrolPoint_0", PatrolPositions);
        Transform[] gates = MakePoints(scene, "Gates_09", "Gate_", GatePositions);

        // Adım 5–6, 11, 13: hırsız prefabı
        Map9Enemy enemyPrefab = MakeEnemyPrefab(alert, sfx);

        // Adım 17: HUD'da dalga satırı — sağ üst köşe
        TMP_Text waveText = MakeWaveText(canvas, timeText);

        // Adım 18–19: Waves_09 objesi, kendi hoparlörü ve eğri
        GameObject wavesGo = FindOrMakeRoot(scene, "Waves_09", Vector3.zero);
        AudioSource speaker = wavesGo.GetComponent<AudioSource>();
        if (speaker == null) speaker = Undo.AddComponent<AudioSource>(wavesGo);
        Undo.RecordObject(speaker, "Map9 Waves AudioSource");
        speaker.playOnAwake = false;
        speaker.spatialBlend = 0f;   // çan her yerde aynı: bütün labirente duyurulur
        if (sfx != null) speaker.outputAudioMixerGroup = sfx;

        Map9WaveSpawner spawner = wavesGo.GetComponent<Map9WaveSpawner>();
        if (spawner == null) spawner = Undo.AddComponent<Map9WaveSpawner>(wavesGo);
        FillSpawner(spawner, enemyPrefab, gates, patrol, waveText, bell);

        // pişen haritayı sına: her nokta mavinin üstünde mi, kapılardan oyuncuya yol var mı?
        string report = Check(patrol, gates, player.transform.position);

        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Hafta 11 kurulumu bitti. Sahneyi Cmd+S ile kaydet, sonra File → Save Project.\n" + report);
        EditorUtility.DisplayDialog("Hafta 11 Kur", report + "\n\nSahneyi Cmd+S ile kaydetmeyi unutma.", "Tamam");
    }

    // ---------- NavMesh ----------

    // Final kurulumu da bunu çağırır: harita 101.4 m olunca alan 120 m
    public static NavMeshData Bake(float areaSize)
    {
        Bounds area = new Bounds(Vector3.zero, new Vector3(areaSize, 20f, areaSize));   // Hafta 11: labirent 39 × 39 m
        List<NavMeshBuildSource> all = new List<NavMeshBuildSource>();
        UnityEngine.AI.NavMeshBuilder.CollectSources(area, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
            new List<NavMeshBuildMarkup>(), all);

        // sadece duran, katı şeyler: tetikleyiciler ve Rigidbody'liler haritaya girmez
        List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        foreach (NavMeshBuildSource s in all)
        {
            Collider c = s.component as Collider;
            if (c == null || c.isTrigger || c.attachedRigidbody != null) continue;
            sources.Add(s);
        }

        // Humanoid ajan: yarıçap 0.5 m — mavi her duvardan yarım metre önce biter
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        NavMeshData data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources, area, Vector3.zero, Quaternion.identity);
        data.name = "NavMesh-Map_9";

        // harita bir dosya: sahnenin yanında, commit'lenir
        if (!AssetDatabase.IsValidFolder(NavDir)) AssetDatabase.CreateFolder("Assets/Scenes", "Map_9");
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath) != null) AssetDatabase.DeleteAsset(NavPath);
        AssetDatabase.CreateAsset(data, NavPath);
        Debug.Log("NavMesh pişirildi: " + sources.Count + " parça → " + NavPath);
        return data;
    }

    private static string Check(Transform[] patrol, Transform[] gates, Vector3 start)
    {
        NavMeshTriangulation t = NavMesh.CalculateTriangulation();
        string report = "NavMesh: " + t.indices.Length / 3 + " üçgen.";
        List<Transform> points = new List<Transform>(patrol);
        points.AddRange(gates);
        foreach (Transform p in points)
            if (!NavMesh.SamplePosition(p.position, out _, 1f, NavMesh.AllAreas))
                report += "\n⚠ " + p.name + " mavinin dışında! Bir koridorun ortasına taşı.";

        NavMeshPath path = new NavMeshPath();
        foreach (Transform g in gates)
        {
            NavMesh.CalculatePath(g.position, start, NavMesh.AllAreas, path);
            if (path.status != NavMeshPathStatus.PathComplete)
                report += "\n⚠ " + g.name + "'den oyuncunun başlangıcına yol yok.";
        }
        if (!report.Contains("⚠")) report += "\nTüm devriye noktaları ve kapılar mavide; her kapıdan başlangıca yol var ✓";
        return report;
    }

    // ---------- noktalar ----------

    private static Transform[] MakePoints(Scene scene, string parentName, string prefix, Vector3[] positions)
    {
        Transform parent = FindOrMakeRoot(scene, parentName, Vector3.zero).transform;
        Transform[] points = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            string name = prefix + (i + 1);
            Transform t = parent.Find(name);
            if (t == null)
            {
                GameObject go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, "Map9 " + name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = positions[i];   // elle taşındıysa ezme: sadece yeni olana
                t = go.transform;
            }
            points[i] = t;
        }
        return points;
    }

    // ---------- hırsız ----------

    private static Map9Enemy MakeEnemyPrefab(AudioClip alert, AudioMixerGroup sfx)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null) return existing.GetComponent<Map9Enemy>();   // elle düzenlenmiş prefabı ezme

        Material body = Mat(EnemyMatPath, new Color32(0x8E, 0x44, 0xAD, 255));   // mor
        Material visor = Mat(VisorMatPath, new Color32(0xFF, 0xD2, 0x3F, 255));  // sarı vizör: nereye baktığı

        // gövde: 2 m'lik kapsül — dokunur ama itmez
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "M9_Hirsiz";
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = body;
        go.GetComponent<CapsuleCollider>().isTrigger = true;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;    // yerçekimi yok, itme yok — hareketli bir tetikleyici
        rb.useGravity = false;

        GameObject v = GameObject.CreatePrimitive(PrimitiveType.Cube);
        v.name = "Visor";
        Object.DestroyImmediate(v.GetComponent<BoxCollider>());   // vizör oyuncuyu itmesin
        v.transform.SetParent(go.transform, false);
        v.transform.localPosition = new Vector3(0f, 0.5f, 0.45f);
        v.transform.localScale = new Vector3(0.7f, 0.2f, 0.3f);
        v.GetComponent<MeshRenderer>().sharedMaterial = visor;

        // bacaklar: oyuncu 4 m/sn koşar — 2.5–3.5 m/sn'lik hırsızdan beceriyle kaçılır
        NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
        agent.agentTypeID = 0;
        agent.baseOffset = 1f;      // kapsülün yarı boyu: zemine basar
        agent.speed = 3f;
        agent.angularSpeed = 360f;
        agent.acceleration = 12f;
        agent.stoppingDistance = 0f;
        agent.radius = 0.5f;
        agent.height = 2f;

        // dokunuş: Hafta 5'in canavar vuruşu — portakal düşer, can azalır. Yeniden yazmıyoruz.
        go.AddComponent<Map9MonsterHit>();

        // 3D ses: "seni gördüm" sesi nereden geliyorsa oradan duyulur
        AudioSource voice = go.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.minDistance = 2f;
        voice.maxDistance = 20f;
        if (sfx != null) voice.outputAudioMixerGroup = sfx;

        Map9Enemy enemy = go.AddComponent<Map9Enemy>();
        SetRef(enemy, "body", mr);
        SetRef(enemy, "alertSound", alert);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        Debug.Log("Prefab oluşturuldu: " + PrefabPath + " (Patrol Points boş: prefab sahnedeki objeleri tutamaz — Setup verir)");
        return prefab.GetComponent<Map9Enemy>();
    }

    // Hafta 2'deki canavar malzemesinin kopyası, yeni renkte (dersteki M_Hazard → Ctrl+D)
    private static Material Mat(string path, Color color)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Material source = AssetDatabase.LoadAssetAtPath<Material>(BaseMatPath);
        m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = color;   // URP Lit: Base Map rengi
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------- HUD ----------

    private static TMP_Text MakeWaveText(Transform canvas, Transform timeText)
    {
        Transform t = canvas.Find("WaveText");
        if (t != null) return t.GetComponent<TMP_Text>();

        // TimeText → Ctrl+D → WaveText: aynı yazı tipi, aynı kontur
        GameObject go = Object.Instantiate(timeText.gameObject, canvas);
        go.name = "WaveText";
        Undo.RegisterCreatedObjectUndo(go, "Map9 WaveText");
        go.transform.SetSiblingIndex(timeText.GetSiblingIndex() + 1);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(1f, 1f);   // sağ üst köşe
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-40f, -40f);
        rt.sizeDelta = new Vector2(360f, 80f);

        TMP_Text tmp = go.GetComponent<TMP_Text>();
        tmp.alignment = TextAlignmentOptions.MidlineRight;
        tmp.text = "Dalga 1/3";   // sadece yer tutucu: Start boşaltır
        Debug.Log("WaveText oluşturuldu.");
        return tmp;
    }

    // ---------- dalgalar ----------

    private static void FillSpawner(Map9WaveSpawner spawner, Map9Enemy prefab, Transform[] gates, Transform[] patrol, TMP_Text waveText, AudioClip bell)
    {
        SerializedObject so = new SerializedObject(spawner);
        so.FindProperty("enemyPrefab").objectReferenceValue = prefab;
        so.FindProperty("waveText").objectReferenceValue = waveText;
        so.FindProperty("warnSound").objectReferenceValue = bell;
        SetArray(so.FindProperty("gates"), gates);
        SetArray(so.FindProperty("patrolPoints"), patrol);

        // eğri: yüksel, sonra bekle — elle ayarlandıysa ezme
        SerializedProperty waves = so.FindProperty("waves");
        if (waves.arraySize == 0)
        {
            float[] start = { 10f, 35f, 60f };
            int[] count = { 1, 2, 2 };
            float[] speed = { 2.5f, 3f, 3.5f };   // oyuncu 4 m/sn: sonuncusu bile beceriyle atlatılır
            waves.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                SerializedProperty w = waves.GetArrayElementAtIndex(i);
                w.FindPropertyRelative("startTime").floatValue = start[i];
                w.FindPropertyRelative("count").intValue = count[i];
                w.FindPropertyRelative("speed").floatValue = speed[i];
            }
        }
        so.ApplyModifiedProperties();
    }

    private static void SetArray(SerializedProperty prop, Object[] items)
    {
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    // ---------- yardımcılar ----------

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root.transform;
        return null;
    }

    private static GameObject FindOrMakeRoot(Scene scene, string name, Vector3 position)
    {
        Transform t = FindRoot(scene, name);
        if (t != null) return t.gameObject;
        GameObject go = new GameObject(name);
        go.transform.position = position;
        Undo.RegisterCreatedObjectUndo(go, "Map9 " + name);
        Debug.Log(name + " oluşturuldu.");
        return go;
    }

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
