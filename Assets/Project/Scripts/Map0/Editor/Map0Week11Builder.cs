using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

// 11. hafta: NavMesh, devriye noktaları, kapılar, düşman prefabı, dalgalar ve hırsız ipucu
public static class Map0Week11Builder
{
    const string ScenePath = "Assets/Scenes/Map_0.unity";
    const string NavMeshDir = "Assets/Scenes/Map_0";
    const string NavMeshPath = NavMeshDir + "/NavMesh-Map0_Week1_Arena.asset";
    const string SoundDir = "Assets/Project/Audio/Map0/W10_Sounds";
    const string MixerPath = "Assets/Project/Audio/Map0/Map0_GameMixer.mixer";
    const string PrefabDir = "Assets/Project/Art/Prefabs/Map0";
    const string EnemyPrefabPath = PrefabDir + "/Map0_Enemy.prefab";
    const string HazardPrefabPath = PrefabDir + "/Map0_Tehlike.prefab";
    const string PatrolRootName = "Map0_Week11_Patrol";
    const string GatesRootName = "Map0_Week11_Gates";
    const string WavesRootName = "Map0_Week11_Waves";
    const string HintPrefix = "Map0_Egitim_Ipucu_";

    [MenuItem("Map0/Hafta 11 Düşman ve Dalgaları Kur")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Map_0")
        {
            EditorUtility.DisplayDialog("Map0", "Önce Assets/Scenes/Map_0.unity sahnesini aç.", "Tamam");
            return;
        }
        if (!BuildInScene()) return;
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Map0 Hafta 11 kuruldu: NavMesh, devriye, kapılar, düşman, dalgalar ve hırsız ipucu. Sahneyi kaydet (Ctrl+S).");
    }

    // komut satırından: -executeMethod Map0Week11Builder.BuildBatch
    public static void BuildBatch()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (!BuildInScene()) { EditorApplication.Exit(1); return; }
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Map0 Hafta 11 batch: kuruldu ve kaydedildi.");
    }

    static bool BuildInScene()
    {
        GameObject arena = FindRoot("Map0_Week1_Arena");
        GameObject hud = FindRoot("Map0_Week7_HUD");
        if (arena == null || hud == null)
        {
            Debug.LogError("Map0 Hafta 11: Arena ya da Hafta 7 HUD bulunamadı.");
            return false;
        }
        GameObject egitim = FindRoot("Map0_Egitim");
        if (egitim == null)
        {
            Debug.LogError("Map0 Hafta 11: Map0_Egitim kökü bulunamadı.");
            return false;
        }
        RectTransform hudRect = hud.GetComponent<RectTransform>();
        if (hudRect == null)
        {
            Debug.LogError("Map0 Hafta 11: HUD üzerinde RectTransform yok.");
            return false;
        }
        Transform walls = arena.transform.Find("Map0_Week1_Duvarlar");
        if (walls == null)
        {
            Debug.LogError("Map0 Hafta 11: Arena/Map0_Week1_Duvarlar bulunamadı.");
            return false;
        }
        Transform hints = egitim.transform.Find("Map0_Egitim_Ipuclari");
        if (hints == null)
        {
            Debug.LogError("Map0 Hafta 11: Map0_Egitim/Map0_Egitim_Ipuclari bulunamadı.");
            return false;
        }

        // önceki çalıştırmadan kalan kökleri sil
        foreach (string old in new[] { PatrolRootName, GatesRootName, WavesRootName })
        {
            GameObject found = FindRoot(old);
            if (found != null) Object.DestroyImmediate(found);
        }

        AudioClip hit = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundDir + "/hit.wav");
        if (hit == null)
        {
            Debug.LogError("Map0 Hafta 11: hit.wav bulunamadı.");
            return false;
        }
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        AudioMixerGroup sfxGroup = mixer != null ? FindGroup(mixer, "SFX") : null;
        if (mixer == null || sfxGroup == null)
        {
            Debug.LogError("Map0 Hafta 11: Map0_GameMixer.mixer ya da SFX grubu bulunamadı.");
            return false;
        }

        // ---------- 1) Kaideler NavMesh'te engel olsun ----------
        foreach (CapsuleCollider col in Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include))
        {
            GameObject go = col.gameObject;
            if (!go.name.EndsWith("_Tas") || !go.transform.IsChildOf(egitim.transform)) continue;
            NavMeshObstacle obstacle = go.GetComponent<NavMeshObstacle>();
            if (obstacle == null) obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.center = Vector3.zero;
            obstacle.radius = 0.5f;
            obstacle.height = 2f;
            obstacle.carving = true;
        }

        // ---------- 2) Duvar tepeleri yürünür olmasın ----------
        int notWalkable = NavMesh.GetAreaFromName("Not Walkable");
        if (notWalkable < 0)
        {
            Debug.LogError("Map0 Hafta 11: 'Not Walkable' NavMesh alanı bulunamadı.");
            return false;
        }
        NavMeshModifier modifier = walls.GetComponent<NavMeshModifier>();
        if (modifier == null) modifier = walls.gameObject.AddComponent<NavMeshModifier>();
        modifier.overrideArea = true;
        modifier.area = notWalkable;
        modifier.applyToChildren = true;

        // ---------- 3) Arena NavMesh yüzeyi ----------
        NavMeshSurface surface = arena.GetComponent<NavMeshSurface>();
        if (surface == null) surface = arena.AddComponent<NavMeshSurface>();
        surface.agentTypeID = 0;
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surface.layerMask = ~0;
        surface.defaultArea = 0;

        if (!AssetDatabase.IsValidFolder(NavMeshDir))
            AssetDatabase.CreateFolder("Assets/Scenes", "Map_0");

        surface.RemoveData();
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath) != null)
            AssetDatabase.DeleteAsset(NavMeshPath);

        surface.BuildNavMesh();
        if (surface.navMeshData == null)
        {
            Debug.LogError("Map0 Hafta 11: Arena NavMesh üretilemedi.");
            return false;
        }
        AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        EditorUtility.SetDirty(surface);

        // ---------- 4) Devriye noktaları ----------
        GameObject patrolRoot = new GameObject(PatrolRootName);
        Vector3[] patrolPositions =
        {
            new Vector3(-3f, 0f, 3f),
            new Vector3(9f, 0f, -3f),
            new Vector3(0f, 0f, -9f),
            new Vector3(9f, 0f, -15f)
        };
        Transform[] patrol = new Transform[patrolPositions.Length];
        NavMeshHit navHit;
        for (int i = 0; i < patrolPositions.Length; i++)
        {
            GameObject point = new GameObject("PatrolPoint_" + (i + 1).ToString("00"));
            point.transform.SetParent(patrolRoot.transform, false);
            point.transform.position = patrolPositions[i];
            if (!NavMesh.SamplePosition(patrolPositions[i], out navHit, 0.5f, NavMesh.AllAreas))
            {
                Debug.LogError("Map0 Hafta 11: " + point.name + " NavMesh dışında: " + patrolPositions[i]);
                return false;
            }
            patrol[i] = point.transform;
        }

        // ---------- 5) Kapılar ----------
        GameObject gatesRoot = new GameObject(GatesRootName);
        Vector3[] gatePositions =
        {
            new Vector3(15f, 0f, 3f),
            new Vector3(15f, 0f, -15f),
            new Vector3(-15f, 0f, -15f)
        };
        Quaternion[] gateRotations =
        {
            Quaternion.Euler(0f, -90f, 0f),
            Quaternion.Euler(0f, -90f, 0f),
            Quaternion.Euler(0f, 90f, 0f)
        };
        Transform[] gates = new Transform[gatePositions.Length];
        for (int i = 0; i < gatePositions.Length; i++)
        {
            GameObject gate = new GameObject("Gate_" + (i + 1));
            gate.transform.SetParent(gatesRoot.transform, false);
            gate.transform.position = gatePositions[i];
            gate.transform.rotation = gateRotations[i];
            Map0Week11Visuals.BuildGate(gate);
            if (!NavMesh.SamplePosition(gatePositions[i], out navHit, 0.5f, NavMesh.AllAreas))
            {
                Debug.LogError("Map0 Hafta 11: " + gate.name + " NavMesh dışında: " + gatePositions[i]);
                return false;
            }
            gates[i] = gate.transform;
        }

        // ---------- 6) Düşman prefabı ----------
        Map0Enemy enemyPrefab = BuildEnemyPrefab(hit);
        if (enemyPrefab == null) return false;

        // ---------- 7) Dalga kökü, ses ve HUD kutusu ----------
        GameObject wavesRoot = new GameObject(WavesRootName);
        AudioSource speaker = wavesRoot.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.loop = false;
        speaker.spatialBlend = 0f;
        speaker.pitch = 0.7f; // uyarı sesi çarpma sesinden daha kalın duyulsun
        speaker.outputAudioMixerGroup = sfxGroup;

        Map0WaveSpawner spawner = wavesRoot.AddComponent<Map0WaveSpawner>();
        Map0Week11Visuals.BuildWaveBox(hudRect, out RectTransform waveBox, out TMP_Text waveText, out TMP_Text countdownText);

        SerializedObject so = new SerializedObject(spawner);
        so.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
        SetArray(so.FindProperty("gates"), gates);
        SetArray(so.FindProperty("patrolPoints"), patrol);
        SerializedProperty waves = so.FindProperty("waves");
        waves.arraySize = 3;
        SetWave(waves.GetArrayElementAtIndex(0), 10f, 1, 3f);
        SetWave(waves.GetArrayElementAtIndex(1), 35f, 2, 3.5f);
        SetWave(waves.GetArrayElementAtIndex(2), 60f, 2, 4.2f);
        so.FindProperty("waveText").objectReferenceValue = waveText;
        so.FindProperty("countdownText").objectReferenceValue = countdownText;
        so.FindProperty("waveBox").objectReferenceValue = waveBox;
        so.FindProperty("warnSound").objectReferenceValue = hit;
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---------- 8) Eğitim ipucu: hırsız ----------
        Transform oldHint = hints.Find("Map0_Egitim_Ipucu_14_Hirsiz");
        if (oldHint != null) Object.DestroyImmediate(oldHint.gameObject);

        GameObject hintGo = new GameObject("Map0_Egitim_Ipucu_14_Hirsiz");
        hintGo.transform.SetParent(hints, false);
        hintGo.transform.position = new Vector3(-9f, 1f, 9f);
        BoxCollider box = hintGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(4f, 2f, 3f);
        Map0TutorialHint hint = hintGo.AddComponent<Map0TutorialHint>();
        hint.Configure(4, "Mor hırsız portakalını ister",
            "Portakal taşırken seni görürse kovalar. Ellerin boşsa güvendesin: E ile bırak, uzaklaşsın. 12 metre kaçarsan vazgeçer.",
            null);

        // eski ipuçlarında 4 ve sonrası bir kayar; adlardaki NN sabit kaldığı için tekrar bozulmaz
        foreach (Map0TutorialHint h in Object.FindObjectsByType<Map0TutorialHint>(FindObjectsInactive.Include))
        {
            if (!h.transform.IsChildOf(egitim.transform)) continue;
            string n = h.gameObject.name;
            if (!n.StartsWith(HintPrefix)) continue;
            int at = HintPrefix.Length;
            if (n.Length <= at + 2 || n[at + 2] != '_') continue;
            int nn;
            if (!int.TryParse(n.Substring(at, 2), out nn)) continue;
            if (nn == 14) continue;

            SerializedObject hso = new SerializedObject(h);
            SerializedProperty step = hso.FindProperty("stepNumber");
            if (step == null) continue;
            step.intValue = nn >= 4 ? nn + 1 : nn;
            hso.ApplyModifiedPropertiesWithoutUndo();
        }

        return true;
    }

    // tüm parçalarıyla Map0_Enemy prefabını üretir
    static Map0Enemy BuildEnemyPrefab(AudioClip hit)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(HazardPrefabPath);
        CinemachineImpulseSource impulse = source != null ? source.GetComponent<CinemachineImpulseSource>() : null;
        if (impulse == null)
        {
            Debug.LogError("Map0 Hafta 11: Map0_Tehlike.prefab içinde CinemachineImpulseSource bulunamadı.");
            return null;
        }

        GameObject go = new GameObject("Map0_Enemy");
        CapsuleCollider capsule = go.AddComponent<CapsuleCollider>();
        capsule.isTrigger = true;
        capsule.radius = 0.5f;
        capsule.height = 2f;

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
        agent.baseOffset = 1f;
        agent.speed = 3f;
        agent.angularSpeed = 360f;
        agent.acceleration = 12f;
        agent.stoppingDistance = 0f;
        agent.radius = 0.5f;
        agent.height = 2f;

        Map0Hazard hazard = go.AddComponent<Map0Hazard>();
        SetObject(hazard, "hitSound", hit);

        UnityEditorInternal.ComponentUtility.CopyComponent(impulse);
        UnityEditorInternal.ComponentUtility.PasteComponentAsNew(go);

        Map0Enemy enemy = go.AddComponent<Map0Enemy>();
        GameObject alert = Map0Week11Visuals.BuildEnemyBody(go);
        SetObject(enemy, "alertMark", alert);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, EnemyPrefabPath);
        Object.DestroyImmediate(go);
        if (saved == null)
        {
            Debug.LogError("Map0 Hafta 11: Map0_Enemy.prefab kaydedilemedi.");
            return null;
        }
        return saved.GetComponent<Map0Enemy>();
    }

    // ---------- Yardımcılar ----------

    static void SetArray(SerializedProperty prop, Object[] values)
    {
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static void SetWave(SerializedProperty wave, float startTime, int count, float speed)
    {
        wave.FindPropertyRelative("startTime").floatValue = startTime;
        wave.FindPropertyRelative("count").intValue = count;
        wave.FindPropertyRelative("speed").floatValue = speed;
    }

    static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
    {
        foreach (AudioMixerGroup g in mixer.FindMatchingGroups(""))
            if (g.name == name) return g;
        return null;
    }

    static void SetObject(Object target, string field, Object value)
    {
        if (target == null) return;
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Map0 Hafta 11: " + target.GetType().Name + "." + field + " yok."); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject FindRoot(string name)
    {
        foreach (GameObject r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (r.name == name) return r;
        return null;
    }
}
