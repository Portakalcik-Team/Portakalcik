using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Seviye 9 · Final: tasarım dökümanının (Portakalcik_Oyun_Tasarimi.md) genel kurallarını Map9'a uygular.
// Bizim labirentimiz olduğu gibi kalır: ortada "kale" (39 × 39 m). Etrafına dış labirent eklenir,
// harita dökümanın Seviye 9 ölçüsüne (101.4 × 101.4 m) büyür — tema zaten "Muhafız Kalesi, iç içe geçmiş yapı".
// Tekrar çalıştırılabilir: dış duvarlar, dış canavarlar ve dış ağaçlar her seferinde baştan kurulur.
public static class Map9FinalSetup
{
    private const string MatDir = "Assets/Project/Art/Map9_Materials";
    private const string PrefabDir = "Assets/Project/Art/Prefabs/Map9_EC";
    private const string AudioDir = "Assets/Project/Art/Map9_Audio";

    private const float Cell = 3f;           // hücre 3 m (koridor 3 m, döküman 7)
    private const float WallHeight = 3.5f;   // döküman 7
    private const float Half = 50.7f;        // 101.4 / 2 (döküman 8.3, Seviye 9)
    private const float BorderInner = 46.5f; // dış hücrelerin bittiği yer: kenar duvarı buradan 50.7'ye, 4.2 m kalın

    // dış labirent (33 × 33 hücre, üst satır kuzey). # duvar · . yol — ortadaki 13 × 13 kale burada çizilmez, sahnede duruyor
    // Python ile üretildi ve sınandı: her yol bağlı, çıkışa savaşmadan gidilir, iki ağaç bekçili (bkz. Map9_Denge_Notlari.md)
    private static readonly string[] Grid =
    {
        "#################################",
        "#.....#.#.....#...........#.....#",
        "###.#.#.#.###.#.#######.#.#.#.###",
        "....#...#.....#.#...#...#...#...#",
        "#.###.#.#.#.#.#.#.#.#.###.#.###.#",
        "#.#.#...#...#...#.#.#...#.#...#.#",
        "#.#.###.###.#####.#.###.#####.#.#",
        "#.#.......#.#...#.#...........#.#",
        "#.###.#.###.#.#.###.#.#########.#",
        "#.......#.....#.....#...#.....#.#",
        "#.###.#.#.#############.#.###.#.#",
        "#.#.......#.#.#.#...#.#.........#",
        "###.#.###.#.#.#.#.#.#.#.#.#.###.#",
        "#...#.#...#...........#.#.#.....#",
        "#.#####.#.###.###.###.#.#.#####.#",
        "#.#.......#...#.....#.#.#.....#.#",
        "#.#.#####.#.#.#######.#.#####.###",
        "#.........#.....#.....#.#...#...#",
        "#.###.###.#.#####.#.#.###.#.###.#",
        "#.#...#...#.........#.#...#.....#",
        "#.#.#.#.###.#.###.#.#.#.#.#######",
        "#.#.#.#...#.............#.#.....#",
        "#.#.#.#.#.#############.###.###.#",
        "#.....#.#...#.....#.......#...#.#",
        "#######.###.###.#.#.#####.###.#.#",
        "#.....#.#.#...#...#.#.........#.#",
        "#.###.#.#.###.#.###.###.###.###.#",
        "#.#.#...#.#...#...........#...#.#",
        "#.#.#####.#.#.#############.#.#.#",
        "#.#.......#.............#...#...#",
        "#.#.#####.###.#########.#.#####.#",
        "#.#.....#.................#.....#",
        "#################################",
    };

    // hücre (i, j) → dünya (3i, 0, 3j)
    private static Vector3 C(int i, int j) { return new Vector3(i * Cell, 0f, j * Cell); }

    // çıkış: batı kenarında bir niş, (-16, 13)
    private static readonly Vector3 ExitPos = new Vector3(-48f, 0f, 39f);

    // dış canavarlar: tür, hücre, devriyenin öbür ucu (hepsi yol dışında; Diken_02 iki ağacın bekçisi)
    private struct Placed { public string name; public Map9MonsterKind kind; public int i, j, bi, bj; }
    private static readonly Placed[] OuterMonsters =
    {
        new Placed { name = "Diken_02", kind = Map9MonsterKind.Diken, i = -10, j = -13, bi = -8, bj = -13 },   // bekçi
        new Placed { name = "Diken_03", kind = Map9MonsterKind.Diken, i = 15, j = 13, bi = 13, bj = 13 },
        new Placed { name = "Tilki_02", kind = Map9MonsterKind.Tilki, i = -12, j = 15, bi = -14, bj = 15 },
        new Placed { name = "Tilki_03", kind = Map9MonsterKind.Tilki, i = 12, j = -9, bi = 10, bj = -9 },
        new Placed { name = "Golem_02", kind = Map9MonsterKind.Golem, i = -15, j = 0, bi = -15, bj = 2 },
        new Placed { name = "Golem_03", kind = Map9MonsterKind.Golem, i = 7, j = 3, bi = 7, bj = 1 },
    };

    // ağaçlar: 16 ağaç, 137 portakal (döküman 4). Korunan: bekçiyi öldürmek için gereken portakal + 2
    private struct Tree { public string name; public string old; public int i, j; public int amount; public bool guarded; }
    private static readonly Tree[] CastleTrees =   // kaledeki ağaçlar yerinde kalır, yalnızca portakal ağacı olur
    {
        new Tree { name = "Portakal_02", old = "Mandalina_01", amount = 9 },
        new Tree { name = "Portakal_03", old = "Limon_01", amount = 8, guarded = true },   // Yarasa_01 bekler: 6 + 2
        new Tree { name = "Portakal_04", old = "Limon_02", amount = 9 },
        new Tree { name = "Portakal_05", old = "Limon_03", amount = 9 },
        new Tree { name = "Portakal_06", old = "Limon_04", amount = 9 },
        new Tree { name = "Portakal_07", old = "Limon_05", amount = 9 },
        new Tree { name = "Portakal_08", old = "Limon_06", amount = 9 },
    };
    private static readonly Tree[] OuterTrees =    // çıkmaz yollarda, haritaya dağılmış
    {
        new Tree { name = "Portakal_09", i = 15, j = 15, amount = 10 },
        new Tree { name = "Portakal_10", i = 15, j = 1, amount = 10 },
        new Tree { name = "Portakal_11", i = 11, j = -15, amount = 10 },
        new Tree { name = "Portakal_12", i = -15, j = -15, amount = 10 },
        new Tree { name = "Portakal_13", i = -15, j = 5, amount = 10 },
        new Tree { name = "Portakal_14", i = 1, j = 9, amount = 9 },
        new Tree { name = "Portakal_15", i = -13, j = -11, amount = 4, guarded = true },   // Diken_02 bekler: 5 + 2 = 7
        new Tree { name = "Portakal_16", i = -9, j = -15, amount = 3, guarded = true },
    };
    private const int PortakalTree01Amount = 9;   // ilk ağaç (Portakal_01, kalenin güneybatısı)

    private static readonly Vector3[] Gates = { C(15, -15), C(-13, -15), C(13, 15) };
    private static readonly Vector3[] OuterPatrol = { C(-11, 9), C(-15, -1), C(-1, 15), C(15, 3) };

    // canavar bölgeleri: kökün içinde, yüzü +z
    private struct Zone { public Map9HitZone.Zone zone; public Vector3 c, s; public Zone(Map9HitZone.Zone z, Vector3 center, Vector3 size) { zone = z; c = center; s = size; } }

    private static AudioMixerGroup sfx;
    private static Map9Popup popup;
    private static AudioClip dieSound, alertSound;
    private static Material eyeMat;

    [MenuItem("Tools/Map9/Final Kurulum (Seviye 9 Kuralları)")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_9")
        {
            EditorUtility.DisplayDialog("Final Kurulum", "Play modundan çık ve Map_9 sahnesini aç.", "Tamam");
            return;
        }
        Transform playerRoot = FindRoot(scene, "Player");
        GameObject player = playerRoot != null ? playerRoot.gameObject : null;
        Transform canvas = FindRoot(scene, "Canvas");
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioDir + "/M9_GameMixer.mixer");
        popup = AssetDatabase.LoadAssetAtPath<Map9Popup>(PrefabDir + "/M9_Popup.prefab");
        ParticleSystem burst = AssetDatabase.LoadAssetAtPath<ParticleSystem>(PrefabDir + "/M9_Burst.prefab");
        GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/M9_Agac.prefab");
        if (player == null || canvas == null || mixer == null || popup == null || burst == null || treePrefab == null
            || FindRoot(scene, "Waves_09") == null || FindRoot(scene, "Exit_09") == null)
        {
            EditorUtility.DisplayDialog("Final Kurulum", "Player, Canvas, M9_GameMixer, M9_Popup, M9_Burst, M9_Agac, Waves_09 ya da Exit_09 bulunamadı.\nÖnceki haftaların kurulumu tamam olmalı.", "Tamam");
            return;
        }
        sfx = null;
        foreach (AudioMixerGroup g in mixer.FindMatchingGroups("Master")) if (g.name == "SFX") sfx = g;
        dieSound = Clip("m9_monster_die.ogg");
        alertSound = Clip("m9_enemy_alert.ogg");
        eyeMat = Mat("M9_Goz", new Color32(0xFF, 0xD2, 0x3F, 255), true);

        // 1) harita 101.4 m: zemin, duvar yüksekliği, dış labirent, kenarlar, çıkış nişi
        BuildMap(scene);
        // 2) kale: iki canavar kurala göre kayar (çıkışa savaşmadan giden yol için)
        Move(scene, "Diken_01", new Vector3(-6f, 0f, 9f));
        Move(scene, "Diken_01_PointB", new Vector3(-3f, 0f, 9f));
        Move(scene, "Yarasa_02", new Vector3(-3f, 0f, -3f));
        Face(scene, "Diken_01", 90f);    // devriye doğu-batı: yüzü yürüdüğü yöne (kafası önde)
        Face(scene, "Yarasa_01", 90f);
        Move(scene, "Exit_09", ExitPos);
        // 3) eski "portakalı taşı, çıkışa götür" düzeni kalkar: portakal artık cephane
        RemovePlayerCarry(player);
        Deactivate(scene, "PortakalSpawner_09");
        Deactivate(scene, "PortakalSpawner_Dev_09");
        // 4) oyuncu: ölçüler, silah
        SetupPlayer(player);
        // 5) canavarlar: kaledeki altı + dıştaki altı + dalgalarla üç yarasa = 15 (döküman 3.6, Seviye 9)
        Dictionary<Map9MonsterKind, Map9Enemy> prefabs = MonsterPrefabs();
        SetupCastleMonsters(scene);
        BuildOuterMonsters(scene, prefabs);
        // 6) ağaçlar: 16 portakal ağacı, 137 portakal
        UpdateTreePrefab(treePrefab);
        SetupTrees(scene, treePrefab);
        // 7) dalgalar: Gölge Yarasa, dış kapılardan
        SetupWaves(scene, prefabs[Map9MonsterKind.Yarasa]);
        // 8) ekran: can çubuğu, portakal, nişangâh, ipucu, mini harita, bilgi ekranı
        Map9Hud hud = SetupHud(canvas);
        SetupMinimap(canvas, player.transform, FindRoot(scene, "Exit_09"));
        SetupInfoPanel(canvas);
        // 9) seviye yöneticisi
        SetupRound(scene, canvas, player);
        // 10) NavMesh: büyük harita için yeniden pişir
        Map9NavMesh nav = FindRoot(scene, "NavMesh_09").GetComponent<Map9NavMesh>();
        nav.SetData(null);
        NavMeshData data = Map9Week11Setup.Bake(120f);
        SetRef(nav, "data", data);
        nav.SetData(data);

        string report = Check(scene, player.transform);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Map9 final kurulumu bitti.\n" + report);
        EditorUtility.DisplayDialog("Final Kurulum", report + "\n\nSahneyi Cmd+S ile kaydet.", "Tamam");
    }

    // ---------- 1) harita ----------

    private static void BuildMap(Scene scene)
    {
        // zemin 101.4 × 101.4, taş dokusu aynı sıklıkta (2 m'de bir)
        Transform floor = FindRoot(scene, "Floor");
        floor.localScale = new Vector3(Half * 2f, 1f, Half * 2f);
        floor.position = new Vector3(0f, -0.5f, 0f);
        Material floorMat = floor.GetComponent<Renderer>().sharedMaterial;
        floorMat.SetTextureScale("_BaseMap", Vector2.one * Half);
        EditorUtility.SetDirty(floorMat);

        // kalenin duvarları 3 m → 3.5 m (kalınlıkları, yerleri aynı)
        Transform wall = FindRoot(scene, "WALL");
        foreach (Transform w in wall)
        {
            Vector3 s = w.localScale;
            w.localScale = new Vector3(s.x, WallHeight, s.z);
            w.localPosition = new Vector3(w.localPosition.x, WallHeight / 2f, w.localPosition.z);
        }
        Transform sample = wall.GetChild(0);
        Material wallMat = sample.GetComponent<Renderer>().sharedMaterial;
        int layer = sample.gameObject.layer;

        // dış labirent: her satırdaki bitişik duvar hücreleri tek kutu
        GameObject outer = Rebuild(scene, "WALL_DIS");
        for (int r = 1; r < Grid.Length - 1; r++)
        {
            int j = 16 - r;
            int i = -15;
            while (i <= 15)
            {
                if (!IsOuterWall(i, j)) { i++; continue; }
                int start = i;
                while (i + 1 <= 15 && IsOuterWall(i + 1, j)) i++;
                Box(outer.transform, "Duvar_R" + j + "_C" + start + (i > start ? ".." + i : ""),
                    new Vector3((start + i) * Cell / 2f, WallHeight / 2f, j * Cell),
                    new Vector3((i - start + 1) * Cell, WallHeight, Cell), wallMat, layer);
                i++;
            }
        }
        // kenarlar: 46.5'ten 50.7'ye — dıştan dışa tam 101.4 m
        float t = Half - BorderInner;   // 4.2
        float mid = (Half + BorderInner) / 2f;
        Box(outer.transform, "Kenar_N", new Vector3(0f, WallHeight / 2f, mid), new Vector3(Half * 2f, WallHeight, t), wallMat, layer);
        Box(outer.transform, "Kenar_S", new Vector3(0f, WallHeight / 2f, -mid), new Vector3(Half * 2f, WallHeight, t), wallMat, layer);
        Box(outer.transform, "Kenar_E", new Vector3(mid, WallHeight / 2f, 0f), new Vector3(t, WallHeight, BorderInner * 2f), wallMat, layer);
        // batı kenarında çıkış nişi: z 37.5–40.5 arası 3 m derin oyuk, arkası 1.2 m duvar
        float nishLo = ExitPos.z - 1.5f, nishHi = ExitPos.z + 1.5f;
        Box(outer.transform, "Kenar_W_Guney", new Vector3(-mid, WallHeight / 2f, (-BorderInner + nishLo) / 2f), new Vector3(t, WallHeight, nishLo + BorderInner), wallMat, layer);
        Box(outer.transform, "Kenar_W_Kuzey", new Vector3(-mid, WallHeight / 2f, (nishHi + BorderInner) / 2f), new Vector3(t, WallHeight, BorderInner - nishHi), wallMat, layer);
        Box(outer.transform, "Kenar_W_Nis", new Vector3(-(Half - 0.6f), WallHeight / 2f, ExitPos.z), new Vector3(1.2f, WallHeight, Cell), wallMat, layer);
    }

    private static bool IsOuterWall(int i, int j)
    {
        if (Mathf.Abs(i) <= 6 && Mathf.Abs(j) <= 6) return false;   // kale: sahnede
        return Grid[16 - j][i + 16] == '#';
    }

    private static void Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, int layer)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
    }

    // ---------- 3) eski taşıma düzeni ----------

    private static void RemovePlayerCarry(GameObject player)
    {
        foreach (System.Type t in new[] { typeof(Map9PlayerDrop), typeof(Map9Carry), typeof(Map9Bag) })
        {
            Component c = player.GetComponent(t);
            if (c != null) Undo.DestroyObjectImmediate(c);
        }
    }

    private static void Deactivate(Scene scene, string name)
    {
        Transform t = FindRoot(scene, name);
        if (t != null) t.gameObject.SetActive(false);
    }

    // ---------- 4) oyuncu ve silah ----------

    private static void SetupPlayer(GameObject player)
    {
        Camera cam = player.GetComponentInChildren<Camera>();
        cam.transform.localPosition = new Vector3(0f, 1.6f, 0f);   // göz hizası 1.6 m (döküman 7)
        cam.nearClipPlane = 0.05f;                                  // tabanca kameraya yakın
        CapsuleCollider body = player.GetComponent<CapsuleCollider>();
        body.height = 1.8f;
        body.radius = 0.5f;
        body.center = new Vector3(0f, 0.9f, 0f);

        // patates tabancası: kameranın sağ altında
        Transform old = cam.transform.Find("Tabanca");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Material gunMat = Mat("M9_Tabanca", new Color32(0x3B, 0x4A, 0x3A, 255), false);
        Material orange = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M9_Portakal.mat");
        GameObject gun = new GameObject("Tabanca");
        gun.transform.SetParent(cam.transform, false);
        gun.transform.localPosition = new Vector3(0.28f, -0.27f, 0.5f);
        Part(gun.transform, "Govde", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.12f, 0.14f, 0.32f), Vector3.zero, gunMat);
        Part(gun.transform, "Namlu", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.3f), new Vector3(0.09f, 0.14f, 0.09f), new Vector3(90f, 0f, 0f), gunMat);
        Part(gun.transform, "Kabze", PrimitiveType.Cube, new Vector3(0f, -0.13f, -0.07f), new Vector3(0.09f, 0.18f, 0.1f), new Vector3(15f, 0f, 0f), gunMat);
        Part(gun.transform, "Portakal", PrimitiveType.Sphere, new Vector3(0f, 0.11f, 0.02f), Vector3.one * 0.12f, Vector3.zero, orange);
        GameObject muzzle = new GameObject("Namlu_Ucu");
        muzzle.transform.SetParent(gun.transform, false);
        muzzle.transform.localPosition = new Vector3(0f, 0.02f, 0.46f);
        foreach (Renderer r in gun.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // fırlatılan portakal prefabı: 0.2 m küre (döküman 7)
        GameObject shotGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shotGo.name = "M9_PortakalMermi";
        Object.DestroyImmediate(shotGo.GetComponent<Collider>());   // fizik yok: kendisi süpürür
        shotGo.transform.localScale = Vector3.one * 0.2f;
        shotGo.GetComponent<Renderer>().sharedMaterial = orange;
        Map9OrangeShot shot = shotGo.AddComponent<Map9OrangeShot>();
        SetRef(shot, "splatPrefab", AssetDatabase.LoadAssetAtPath<ParticleSystem>(PrefabDir + "/M9_Burst.prefab"));
        SetRef(shot, "splatSound", Clip("m9_splat.ogg"));
        SetRef(shot, "headSound", Clip("m9_headshot.ogg"));
        SetRef(shot, "output", sfx);
        GameObject shotPrefab = PrefabUtility.SaveAsPrefabAsset(shotGo, PrefabDir + "/M9_PortakalMermi.prefab");
        Object.DestroyImmediate(shotGo);

        Map9Launcher launcher = player.GetComponent<Map9Launcher>();
        if (launcher == null) launcher = Undo.AddComponent<Map9Launcher>(player);
        SetRef(launcher, "shotPrefab", shotPrefab.GetComponent<Map9OrangeShot>());
        SetRef(launcher, "cameraTransform", cam.transform);
        SetRef(launcher, "muzzle", muzzle.transform);
        SetRef(launcher, "gun", gun.transform);
        SetRef(launcher, "shootSound", Clip("m9_shoot.ogg"));
        SetRef(launcher, "emptySound", Clip("m9_empty.ogg"));
    }

    private static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localEulerAngles = euler;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    // ---------- 5) canavarlar ----------

    // kaledeki altı canavar: yerleri ve hareketleri bizim; türleri, ölçüleri (döküman 7), canları ve bölgeleri eklenir
    private static void SetupCastleMonsters(Scene scene)
    {
        Material golem = Mat("M9_Golem", new Color32(0x6E, 0x6A, 0x5E, 255), false);
        Castle(scene, "Canavar_R9C6", Map9MonsterKind.Golem, new Vector3(0f, 1.25f, 0f), new Vector3(1.5f, 2.5f, 1.2f), golem,
            new[] { new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 2.2f, 0f), new Vector3(1.5f, 0.6f, 1.2f)),
                    new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 0.95f, 0f), new Vector3(1.5f, 1.9f, 1.2f)) },
            new Vector3(0.3f, 2.2f, 0.62f), 0.18f, new Vector3(0f, 1.3f, 0f), new Vector3(2.4f, 2.6f, 2.2f));
        Castle(scene, "Diken_01", Map9MonsterKind.Diken, new Vector3(0f, 0.25f, 0.05f), new Vector3(1f, 0.5f, 1.3f), null,
            new[] { new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 0.25f, 0.5f), new Vector3(1f, 0.5f, 0.4f)),
                    new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 0.25f, -0.15f), new Vector3(1f, 0.5f, 0.9f)) },
            new Vector3(0.2f, 0.42f, 0.71f), 0.12f, new Vector3(0f, 0.5f, 0f), new Vector3(1.8f, 1.2f, 2.1f));
        Zone[] bat =
        {
            new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 1.5f, 0.2f), new Vector3(0.4f, 0.3f, 0.2f)),
            new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 1.5f, -0.1f), new Vector3(0.4f, 0.3f, 0.4f)),
            new Zone(Map9HitZone.Zone.Uzuv, new Vector3(0.35f, 1.5f, 0f), new Vector3(0.3f, 0.3f, 0.6f)),
            new Zone(Map9HitZone.Zone.Uzuv, new Vector3(-0.35f, 1.5f, 0f), new Vector3(0.3f, 0.3f, 0.6f)),
        };
        Castle(scene, "Yarasa_01", Map9MonsterKind.Yarasa, new Vector3(0f, 1.5f, 0f), new Vector3(1f, 0.3f, 0.6f), null, bat,
            new Vector3(0.1f, 1.6f, 0.31f), 0.08f, new Vector3(0f, 1.2f, 0f), new Vector3(1.8f, 2.4f, 1.6f));
        Castle(scene, "Yarasa_02", Map9MonsterKind.Yarasa, new Vector3(0f, 1.5f, 0f), new Vector3(1f, 0.3f, 0.6f), null, bat,
            new Vector3(0.1f, 1.6f, 0.31f), 0.08f, new Vector3(0f, 1.2f, 0f), new Vector3(1.8f, 2.4f, 1.6f));
        Castle(scene, "Tilki_01", Map9MonsterKind.Tilki, new Vector3(0f, 0.5f, 0.05f), new Vector3(0.55f, 1f, 1.4f), null,
            new[] { new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 0.8f, 0.55f), new Vector3(0.55f, 0.4f, 0.4f)),
                    new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 0.6f, -0.1f), new Vector3(0.55f, 0.5f, 1f)),
                    new Zone(Map9HitZone.Zone.Uzuv, new Vector3(0f, 0.15f, 0.05f), new Vector3(0.55f, 0.3f, 1.4f)) },
            new Vector3(0.12f, 0.85f, 0.76f), 0.1f, new Vector3(0f, 0.6f, 0f), new Vector3(1.4f, 1.4f, 2.2f));
        // Muhafız: 3 m (koridoru neredeyse kaplar) — gözü kendi Goz şeridi
        Castle(scene, "Muhafiz_01", Map9MonsterKind.Muhafiz, Vector3.zero, Vector3.one * 1.25f, null,
            new[] { new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 2.65f, 0f), new Vector3(2.25f, 0.7f, 2.25f)),
                    new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 1.15f, 0f), new Vector3(2.25f, 2.3f, 2.25f)) },
            Vector3.zero, 0f, new Vector3(0f, 1.5f, 0f), new Vector3(3f, 3f, 3f));
    }

    private static void Castle(Scene scene, string name, Map9MonsterKind kind, Vector3 visualPos, Vector3 visualScale, Material visualMat,
        Zone[] zones, Vector3 eye, float eyeSize, Vector3 attackCenter, Vector3 attackSize)
    {
        Transform root = FindRoot(scene, name);
        if (root == null) { Debug.LogWarning(name + " bulunamadı"); return; }
        Transform visual = root.Find("Visual");
        visual.localPosition = visualPos;
        visual.localScale = visualScale;
        if (visualMat != null) visual.GetComponent<Renderer>().sharedMaterial = visualMat;

        Renderer[] eyes = kind == Map9MonsterKind.Muhafiz
            ? new[] { visual.Find("Goz").GetComponent<Renderer>() }
            : Eyes(root, eye, eyeSize);
        MonsterBrain(root.gameObject, kind, zones, eyes, attackCenter, attackSize);
        BobWithBody(root, visual.GetComponent<Map9Bobber>());
    }

    // gövdesi süzülen yarasa (Yarasa_01): gözleri ve vurulma bölgeleri de aynı ritimle süzülür
    private static void BobWithBody(Transform root, Map9Bobber bob)
    {
        if (bob == null) return;
        foreach (string n in new[] { "Gozler", "Bolgeler" })
        {
            Transform t = root.Find(n);
            if (t == null || t.GetComponent<Map9Bobber>() != null) continue;
            EditorUtility.CopySerialized(bob, t.gameObject.AddComponent<Map9Bobber>());
        }
    }

    // canavarı canlandıran bileşenler — kalede ve prefablarda aynı
    private static void MonsterBrain(GameObject go, Map9MonsterKind kind, Zone[] zones, Renderer[] eyes, Vector3 attackCenter, Vector3 attackSize)
    {
        // saldırı alanı: kökteki tetikleyici kutu
        BoxCollider attack = go.GetComponent<BoxCollider>();
        if (attack == null) attack = go.AddComponent<BoxCollider>();
        attack.isTrigger = true;
        attack.center = attackCenter;
        attack.size = attackSize;
        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb == null) rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;   // NavMesh'e girmez, oyuncuyu itmez
        rb.useGravity = false;

        // vurulabilir bölgeler
        Transform old = go.transform.Find("Bolgeler");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject holder = new GameObject("Bolgeler");
        holder.transform.SetParent(go.transform, false);
        Map9Monster monster = go.GetComponent<Map9Monster>();
        if (monster == null) monster = go.AddComponent<Map9Monster>();
        foreach (Zone z in zones)
        {
            GameObject zg = new GameObject(z.zone.ToString());
            zg.transform.SetParent(holder.transform, false);
            zg.transform.localPosition = z.c;
            BoxCollider bc = zg.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = z.s;
            Map9HitZone hz = zg.AddComponent<Map9HitZone>();
            hz.zone = z.zone;
            hz.owner = monster;
        }

        SerializedObject so = new SerializedObject(monster);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.FindProperty("popupPrefab").objectReferenceValue = popup;
        so.FindProperty("dieSound").objectReferenceValue = dieSound;
        so.FindProperty("output").objectReferenceValue = sfx;
        so.ApplyModifiedProperties();

        if (go.GetComponent<Map9MonsterHit>() == null) go.AddComponent<Map9MonsterHit>();

        // bacaklar: Humanoid ajan (NavMesh bununla pişti); hızı türünden
        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (agent == null) agent = go.AddComponent<NavMeshAgent>();
        agent.agentTypeID = 0;
        agent.baseOffset = 0f;
        agent.radius = 0.5f;
        agent.height = 2f;
        agent.speed = Map9MonsterStats.Speed(kind);
        agent.angularSpeed = 360f;
        agent.acceleration = 16f;
        agent.stoppingDistance = 0.8f;

        // 3D ses: "seni gördüm" nereden geliyorsa oradan
        AudioSource voice = go.GetComponent<AudioSource>();
        if (voice == null) voice = go.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.minDistance = 2f;
        voice.maxDistance = 25f;
        voice.outputAudioMixerGroup = sfx;

        Map9Enemy ai = go.GetComponent<Map9Enemy>();
        if (ai == null) ai = go.AddComponent<Map9Enemy>();
        SerializedObject eo = new SerializedObject(ai);
        SerializedProperty ep = eo.FindProperty("eyes");
        ep.arraySize = eyes.Length;
        for (int k = 0; k < eyes.Length; k++) ep.GetArrayElementAtIndex(k).objectReferenceValue = eyes[k];
        eo.FindProperty("alertSound").objectReferenceValue = alertSound;
        eo.ApplyModifiedProperties();
    }

    // iki göz: sarı, seni görünce kırmızı (Map9Enemy boyar)
    private static Renderer[] Eyes(Transform root, Vector3 eye, float size)
    {
        Transform old = root.Find("Gozler");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject g = new GameObject("Gozler");
        g.transform.SetParent(root, false);
        Renderer l = Part(g.transform, "Goz_L", PrimitiveType.Sphere, new Vector3(-eye.x, eye.y, eye.z), Vector3.one * size, Vector3.zero, eyeMat).GetComponent<Renderer>();
        Renderer r = Part(g.transform, "Goz_R", PrimitiveType.Sphere, new Vector3(eye.x, eye.y, eye.z), Vector3.one * size, Vector3.zero, eyeMat).GetComponent<Renderer>();
        return new[] { l, r };
    }

    // yeni canavar prefabları (dış labirent ve dalgalar): ilkel şekillerden, ölçüler döküman 7
    private static Dictionary<Map9MonsterKind, Map9Enemy> MonsterPrefabs()
    {
        Dictionary<Map9MonsterKind, Map9Enemy> map = new Dictionary<Map9MonsterKind, Map9Enemy>();
        map[Map9MonsterKind.Diken] = MonsterPrefab("M9_Diken", Map9MonsterKind.Diken);
        map[Map9MonsterKind.Yarasa] = MonsterPrefab("M9_Yarasa", Map9MonsterKind.Yarasa);
        map[Map9MonsterKind.Tilki] = MonsterPrefab("M9_Tilki", Map9MonsterKind.Tilki);
        map[Map9MonsterKind.Golem] = MonsterPrefab("M9_Golem", Map9MonsterKind.Golem);
        return map;
    }

    private static Map9Enemy MonsterPrefab(string name, Map9MonsterKind kind)
    {
        string path = PrefabDir + "/" + name + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing.GetComponent<Map9Enemy>();   // elle düzenlendiyse ezme

        GameObject go = new GameObject(name);
        GameObject v = new GameObject("Visual");
        v.transform.SetParent(go.transform, false);
        Zone[] zones;
        Vector3 eye; float eyeSize; Vector3 ac, asz;
        switch (kind)
        {
            case Map9MonsterKind.Diken:   // 0.5 m boy, 1 m en: yerde sürünür, sırtı dikenli
            {
                Material m = Mat("M9_Diken", new Color32(0x5B, 0x4A, 0x2E, 255), false);
                Part(v.transform, "Govde", PrimitiveType.Sphere, new Vector3(0f, 0.25f, -0.1f), new Vector3(1f, 0.5f, 1f), Vector3.zero, m);
                Part(v.transform, "Kafa", PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0.55f), new Vector3(0.55f, 0.4f, 0.4f), Vector3.zero, m);
                for (int k = 0; k < 5; k++)
                    Part(v.transform, "Diken" + k, PrimitiveType.Cube, new Vector3((k - 2) * 0.16f, 0.5f, -0.1f - Mathf.Abs(k - 2) * 0.08f), new Vector3(0.1f, 0.32f, 0.1f), new Vector3(-25f, 0f, (k - 2) * 15f), m);
                zones = new[] { new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 0.25f, 0.55f), new Vector3(0.6f, 0.45f, 0.4f)),
                                new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 0.25f, -0.1f), new Vector3(1f, 0.5f, 1f)) };
                eye = new Vector3(0.14f, 0.35f, 0.72f); eyeSize = 0.12f; ac = new Vector3(0f, 0.5f, 0f); asz = new Vector3(1.8f, 1.2f, 2.1f);
                break;
            }
            case Map9MonsterKind.Yarasa:   // 1.5 m yükseklikte uçar, 1 m kanat
            {
                Material m = Mat("M9_Yarasa", new Color32(0x3B, 0x2F, 0x4A, 255), false);
                Part(v.transform, "Govde", PrimitiveType.Sphere, new Vector3(0f, 1.5f, -0.05f), new Vector3(0.45f, 0.4f, 0.5f), Vector3.zero, m);
                Part(v.transform, "Kafa", PrimitiveType.Sphere, new Vector3(0f, 1.55f, 0.3f), Vector3.one * 0.32f, Vector3.zero, m);
                Part(v.transform, "Kanat_L", PrimitiveType.Cube, new Vector3(-0.5f, 1.55f, 0f), new Vector3(0.6f, 0.04f, 0.4f), new Vector3(0f, 0f, 15f), m);
                Part(v.transform, "Kanat_R", PrimitiveType.Cube, new Vector3(0.5f, 1.55f, 0f), new Vector3(0.6f, 0.04f, 0.4f), new Vector3(0f, 0f, -15f), m);
                Part(v.transform, "Kulak_L", PrimitiveType.Cube, new Vector3(-0.08f, 1.74f, 0.3f), new Vector3(0.06f, 0.14f, 0.06f), Vector3.zero, m);
                Part(v.transform, "Kulak_R", PrimitiveType.Cube, new Vector3(0.08f, 1.74f, 0.3f), new Vector3(0.06f, 0.14f, 0.06f), Vector3.zero, m);
                zones = new[] { new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 1.55f, 0.3f), new Vector3(0.34f, 0.34f, 0.3f)),
                                new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 1.5f, -0.05f), new Vector3(0.45f, 0.4f, 0.5f)),
                                new Zone(Map9HitZone.Zone.Uzuv, new Vector3(-0.55f, 1.55f, 0f), new Vector3(0.6f, 0.12f, 0.45f)),
                                new Zone(Map9HitZone.Zone.Uzuv, new Vector3(0.55f, 1.55f, 0f), new Vector3(0.6f, 0.12f, 0.45f)) };
                eye = new Vector3(0.08f, 1.6f, 0.44f); eyeSize = 0.08f; ac = new Vector3(0f, 1.2f, 0f); asz = new Vector3(1.8f, 2.4f, 1.6f);
                Map9Bobber bob = v.AddComponent<Map9Bobber>();
                SerializedObject bo = new SerializedObject(bob);
                bo.FindProperty("bobHeight").floatValue = 0.15f;
                bo.FindProperty("bobSpeed").floatValue = 4f;
                bo.ApplyModifiedProperties();
                break;
            }
            case Map9MonsterKind.Tilki:   // 1 m boy, 1.5 m uzun, dar
            {
                Material m = Mat("M9_Tilki", new Color32(0xD9, 0x77, 0x2B, 255), false);
                Material white = Mat("M9_TilkiBeyaz", new Color32(0xF2, 0xE8, 0xDA, 255), false);
                Part(v.transform, "Govde", PrimitiveType.Cube, new Vector3(0f, 0.55f, -0.1f), new Vector3(0.5f, 0.45f, 1f), Vector3.zero, m);
                Part(v.transform, "Kafa", PrimitiveType.Cube, new Vector3(0f, 0.8f, 0.6f), new Vector3(0.38f, 0.36f, 0.4f), Vector3.zero, m);
                Part(v.transform, "Burun", PrimitiveType.Cube, new Vector3(0f, 0.74f, 0.86f), new Vector3(0.18f, 0.14f, 0.2f), Vector3.zero, white);
                Part(v.transform, "Kulak_L", PrimitiveType.Cube, new Vector3(-0.12f, 1.02f, 0.58f), new Vector3(0.1f, 0.16f, 0.06f), Vector3.zero, m);
                Part(v.transform, "Kulak_R", PrimitiveType.Cube, new Vector3(0.12f, 1.02f, 0.58f), new Vector3(0.1f, 0.16f, 0.06f), Vector3.zero, m);
                Part(v.transform, "Kuyruk", PrimitiveType.Cube, new Vector3(0f, 0.65f, -0.78f), new Vector3(0.16f, 0.16f, 0.5f), new Vector3(-20f, 0f, 0f), white);
                for (int k = 0; k < 4; k++)
                    Part(v.transform, "Bacak" + k, PrimitiveType.Cube, new Vector3(k % 2 == 0 ? -0.17f : 0.17f, 0.17f, k < 2 ? 0.25f : -0.45f), new Vector3(0.12f, 0.34f, 0.12f), Vector3.zero, m);
                zones = new[] { new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 0.8f, 0.65f), new Vector3(0.4f, 0.4f, 0.5f)),
                                new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 0.55f, -0.1f), new Vector3(0.52f, 0.47f, 1.0f)),
                                new Zone(Map9HitZone.Zone.Uzuv, new Vector3(0f, 0.17f, -0.1f), new Vector3(0.5f, 0.34f, 0.9f)) };
                eye = new Vector3(0.1f, 0.88f, 0.81f); eyeSize = 0.09f; ac = new Vector3(0f, 0.6f, 0f); asz = new Vector3(1.4f, 1.4f, 2.2f);
                break;
            }
            default:   // Golem: 2.5 m boy, 1.5 m en, kollu bacaklı taş
            {
                Material m = Mat("M9_Golem", new Color32(0x6E, 0x6A, 0x5E, 255), false);
                Material moss = Mat("M9_Yosun", new Color32(0x4F, 0x7A, 0x3A, 255), false);
                Part(v.transform, "Govde", PrimitiveType.Cube, new Vector3(0f, 1.2f, 0f), new Vector3(1.5f, 1.4f, 1f), Vector3.zero, m);
                Part(v.transform, "Kafa", PrimitiveType.Cube, new Vector3(0f, 2.2f, 0.05f), new Vector3(0.8f, 0.6f, 0.7f), Vector3.zero, m);
                Part(v.transform, "Yosun", PrimitiveType.Cube, new Vector3(0f, 1.92f, 0f), new Vector3(1.3f, 0.12f, 0.9f), Vector3.zero, moss);
                Part(v.transform, "Kol_L", PrimitiveType.Cube, new Vector3(-0.95f, 1.1f, 0f), new Vector3(0.4f, 1.2f, 0.45f), Vector3.zero, m);
                Part(v.transform, "Kol_R", PrimitiveType.Cube, new Vector3(0.95f, 1.1f, 0f), new Vector3(0.4f, 1.2f, 0.45f), Vector3.zero, m);
                Part(v.transform, "Bacak_L", PrimitiveType.Cube, new Vector3(-0.4f, 0.25f, 0f), Vector3.one * 0.5f, Vector3.zero, m);
                Part(v.transform, "Bacak_R", PrimitiveType.Cube, new Vector3(0.4f, 0.25f, 0f), Vector3.one * 0.5f, Vector3.zero, m);
                zones = new[] { new Zone(Map9HitZone.Zone.Kafa, new Vector3(0f, 2.2f, 0.05f), new Vector3(0.8f, 0.6f, 0.7f)),
                                new Zone(Map9HitZone.Zone.Govde, new Vector3(0f, 1.2f, 0f), new Vector3(1.5f, 1.4f, 1f)),
                                new Zone(Map9HitZone.Zone.Uzuv, new Vector3(-0.95f, 1.1f, 0f), new Vector3(0.4f, 1.2f, 0.45f)),
                                new Zone(Map9HitZone.Zone.Uzuv, new Vector3(0.95f, 1.1f, 0f), new Vector3(0.4f, 1.2f, 0.45f)),
                                new Zone(Map9HitZone.Zone.Uzuv, new Vector3(0f, 0.25f, 0f), new Vector3(1.3f, 0.5f, 0.5f)) };
                eye = new Vector3(0.18f, 2.25f, 0.42f); eyeSize = 0.14f; ac = new Vector3(0f, 1.3f, 0f); asz = new Vector3(2.6f, 2.6f, 2f);
                break;
            }
        }
        Renderer[] eyes = Eyes(go.transform, eye, eyeSize);
        MonsterBrain(go, kind, zones, eyes, ac, asz);
        BobWithBody(go.transform, v.GetComponent<Map9Bobber>());
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        Debug.Log("Prefab oluşturuldu: " + path);
        return prefab.GetComponent<Map9Enemy>();
    }

    // dış labirentin altı canavarı: kendi koridorlarında A ↔ B devriye (Hafta 5'in Patroller'ı), görünce kovalar
    private static void BuildOuterMonsters(Scene scene, Dictionary<Map9MonsterKind, Map9Enemy> prefabs)
    {
        GameObject parent = Rebuild(scene, "Canavarlar_Dis");
        GameObject points = Rebuild(scene, "Canavarlar_Dis_Noktalar");
        foreach (Placed p in OuterMonsters)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[p.kind].gameObject, parent.transform);
            go.name = p.name;
            Vector3 a = C(p.i, p.j), b = C(p.bi, p.bj);
            go.transform.position = a;
            go.transform.rotation = Quaternion.LookRotation(b - a);
            GameObject pb = new GameObject(p.name + "_PointB");
            pb.transform.SetParent(points.transform, false);
            pb.transform.position = b;
            Map9Patroller patrol = go.AddComponent<Map9Patroller>();
            SerializedObject so = new SerializedObject(patrol);
            so.FindProperty("pointB").objectReferenceValue = pb.transform;
            so.FindProperty("speed").floatValue = Mathf.Min(2f, Map9MonsterStats.Speed(p.kind));
            so.ApplyModifiedProperties();
        }
    }

    // ---------- 6) ağaçlar ----------

    // ağaç prefabı: 2.5 m boy, 1.5 m taç (döküman 7), tek meyve portakal, taçta portakallar
    private static void UpdateTreePrefab(GameObject prefab)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        Material orange = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M9_Portakal.mat");
        Transform tac = root.transform.Find("Tac");
        tac.localScale = Vector3.one * 1.5f;
        tac.localPosition = new Vector3(tac.localPosition.x, 1.75f, tac.localPosition.z);
        Transform visual = root.transform.Find("Visual");
        visual.localPosition = new Vector3(visual.localPosition.x, 3.0f, visual.localPosition.z);
        visual.GetComponent<Renderer>().sharedMaterial = orange;
        SphereCollider area = root.GetComponent<SphereCollider>();
        area.isTrigger = true;
        area.center = new Vector3(0f, 1f, tac.localPosition.z);
        area.radius = 2.2f;   // yanına gelince E ipucu çıkar

        GameObject[] fruits = Fruits(root.transform, tac.localPosition, orange);
        AudioSource s = root.GetComponent<AudioSource>();
        if (s == null) s = root.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 1f;
        s.minDistance = 2f;
        s.maxDistance = 15f;
        s.outputAudioMixerGroup = sfx;

        Map9FruitTree tree = root.GetComponent<Map9FruitTree>();
        SerializedObject so = new SerializedObject(tree);
        so.FindProperty("visual").objectReferenceValue = visual.gameObject;
        so.FindProperty("pickSound").objectReferenceValue = Clip("m9_pickup.ogg");
        SerializedProperty fp = so.FindProperty("fruits");
        fp.arraySize = fruits.Length;
        for (int k = 0; k < fruits.Length; k++) fp.GetArrayElementAtIndex(k).objectReferenceValue = fruits[k];
        so.ApplyModifiedProperties();
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // taçta 8 portakal, yüzeye dağılmış
    private static GameObject[] Fruits(Transform root, Vector3 crown, Material mat)
    {
        Transform old = root.Find("Portakallar");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject g = new GameObject("Portakallar");
        g.transform.SetParent(root, false);
        g.transform.localPosition = crown;
        GameObject[] list = new GameObject[8];
        for (int k = 0; k < 8; k++)
        {
            float a = k * 2.4f;                    // altın açı: düzgün dağılır
            float y = 0.55f - k * 0.13f;           // yukarıdan aşağı
            float r = Mathf.Sqrt(1f - y * y);
            Vector3 p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * 0.78f;
            list[k] = Part(g.transform, "Portakal_" + k, PrimitiveType.Sphere, p, Vector3.one * 0.22f, Vector3.zero, mat);
        }
        return list;
    }

    private static void SetupTrees(Scene scene, GameObject treePrefab)
    {
        Material orange = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M9_Portakal.mat");
        // kaledeki Agac'lar (TREE altında): yerleri aynı, adları ve verimleri yeni
        Transform treeRoot = FindRoot(scene, "TREE");
        foreach (Tree t in CastleTrees)
        {
            Transform tr = treeRoot.Find(t.name);
            if (tr == null) tr = treeRoot.Find(t.old);
            if (tr == null) { Debug.LogWarning(t.old + " bulunamadı"); continue; }
            tr.name = t.name;
            Transform visual = tr.Find("Visual");
            if (visual != null) visual.GetComponent<Renderer>().sharedMaterial = orange;
            SetTree(tr.GetComponent<Map9FruitTree>(), t.amount, t.guarded);
        }

        // ilk portakal ağacı (Hafta 5): prefab değil — aynı ölçü ve davranış elle
        Transform first = treeRoot.Find("Portakal_01");
        Transform tac = first.Find("Tac");
        tac.localScale = Vector3.one * 1.5f;
        tac.localPosition = new Vector3(tac.localPosition.x, 1.75f, tac.localPosition.z);
        SphereCollider area = first.GetComponent<SphereCollider>();
        if (area == null) area = first.gameObject.AddComponent<SphereCollider>();
        area.isTrigger = true;
        area.center = new Vector3(0f, 1f, tac.localPosition.z);
        area.radius = 2.2f;
        AudioSource s = first.GetComponent<AudioSource>();
        if (s == null) s = first.gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 1f;
        s.minDistance = 2f;
        s.maxDistance = 15f;
        s.outputAudioMixerGroup = sfx;
        GameObject[] fruits = Fruits(first, tac.localPosition, orange);
        Map9FruitTree ft = first.GetComponent<Map9FruitTree>();
        if (ft == null) ft = first.gameObject.AddComponent<Map9FruitTree>();
        SerializedObject so = new SerializedObject(ft);
        so.FindProperty("pickSound").objectReferenceValue = Clip("m9_pickup.ogg");
        SerializedProperty fp = so.FindProperty("fruits");
        fp.arraySize = fruits.Length;
        for (int k = 0; k < fruits.Length; k++) fp.GetArrayElementAtIndex(k).objectReferenceValue = fruits[k];
        so.ApplyModifiedProperties();
        SetTree(ft, PortakalTree01Amount, false);

        // dış labirentin sekiz ağacı
        GameObject parent = Rebuild(scene, "TREE_DIS");
        foreach (Tree t in OuterTrees)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, parent.transform);
            go.name = t.name;
            go.transform.position = C(t.i, t.j);
            SetTree(go.GetComponent<Map9FruitTree>(), t.amount, t.guarded);
        }
    }

    private static void SetTree(Map9FruitTree tree, int amount, bool guarded)
    {
        SerializedObject so = new SerializedObject(tree);
        so.FindProperty("amount").intValue = amount;
        so.FindProperty("guarded").boolValue = guarded;
        so.ApplyModifiedProperties();
    }

    // ---------- 7) dalgalar ----------

    // üç Gölge Yarasa (seviyenin 5 yarasasından 3'ü) dış kapılardan gelir, bütün haritayı dolaşır
    private static void SetupWaves(Scene scene, Map9Enemy bat)
    {
        Transform gatesRoot = FindRoot(scene, "Gates_09");
        for (int k = 0; k < 3; k++)
        {
            Transform g = gatesRoot.Find("Gate_" + (k + 1));
            if (g == null) { g = new GameObject("Gate_" + (k + 1)).transform; g.SetParent(gatesRoot, false); }
            g.position = Gates[k];
        }
        Transform patrolRoot = FindRoot(scene, "Patrol_09");
        for (int k = 0; k < OuterPatrol.Length; k++)
        {
            string n = "PatrolPoint_0" + (k + 5);
            Transform p = patrolRoot.Find(n);
            if (p == null) { p = new GameObject(n).transform; p.SetParent(patrolRoot, false); }
            p.position = OuterPatrol[k];
        }
        List<Transform> patrol = new List<Transform>();
        for (int k = 1; k <= 8; k++) patrol.Add(patrolRoot.Find("PatrolPoint_0" + k));
        List<Transform> gates = new List<Transform>();
        for (int k = 1; k <= 3; k++) gates.Add(gatesRoot.Find("Gate_" + k));

        Map9WaveSpawner spawner = FindRoot(scene, "Waves_09").GetComponent<Map9WaveSpawner>();
        SerializedObject so = new SerializedObject(spawner);
        so.FindProperty("enemyPrefab").objectReferenceValue = bat;
        SetArray(so.FindProperty("gates"), gates.ToArray());
        SetArray(so.FindProperty("patrolPoints"), patrol.ToArray());
        SerializedProperty waves = so.FindProperty("waves");
        float[] start = { 60f, 180f, 300f };   // 1., 3. ve 5. dakika: keşif uzadıkça labirent kalabalıklaşır
        waves.arraySize = 3;
        for (int k = 0; k < 3; k++)
        {
            SerializedProperty w = waves.GetArrayElementAtIndex(k);
            w.FindPropertyRelative("startTime").floatValue = start[k];
            w.FindPropertyRelative("count").intValue = 1;
            w.FindPropertyRelative("prefab").objectReferenceValue = bat;
        }
        so.ApplyModifiedProperties();
    }

    // ---------- 8) ekran ----------

    private static Map9Hud SetupHud(Transform canvas)
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        Material outline = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Outline.mat");
        Sprite ui = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        Map9Hud hud = canvas.GetComponent<Map9Hud>();
        if (hud == null) hud = Undo.AddComponent<Map9Hud>(canvas.gameObject);

        // vurulunca kızaran ekran: en arkada
        GameObject hurt = Child(canvas, "HurtOverlay");
        hurt.transform.SetAsFirstSibling();
        Stretch((RectTransform)hurt.transform);
        Image hurtImg = Img(hurt, null, new Color(0.8f, 0f, 0f, 0f));

        // can çubuğu: sol alt
        GameObject bar = Child(canvas, "HealthBar");
        Place((RectTransform)bar.transform, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(440f, 50f));
        Img(bar, ui, new Color(0f, 0f, 0f, 0.55f)).type = Image.Type.Sliced;
        GameObject fill = Child(bar.transform, "Fill");
        RectTransform frt = (RectTransform)fill.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(5f, 5f); frt.offsetMax = new Vector2(-5f, -5f);
        Image fillImg = Img(fill, ui, Color.green);
        fillImg.type = Image.Type.Sliced;
        TMP_Text healthText = Label(bar.transform, "Value", "100", 34, TextAlignmentOptions.MidlineRight, font, outline);
        Stretch(healthText.rectTransform, new Vector2(12f, 0f), new Vector2(-14f, 0f));
        TMP_Text caption = Label(bar.transform, "Caption", "CAN", 28, TextAlignmentOptions.MidlineLeft, font, outline);
        Stretch(caption.rectTransform, new Vector2(14f, 0f), new Vector2(0f, 0f));
        caption.fontStyle = FontStyles.Bold;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color32(0xE7, 0x4C, 0x3C, 255), 0f), new GradientColorKey(new Color32(0xF1, 0xC4, 0x0F, 255), 0.5f), new GradientColorKey(new Color32(0x2E, 0xCC, 0x71, 255), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

        // portakal: sağ alt
        GameObject oranges = Child(canvas, "Oranges");
        Place((RectTransform)oranges.transform, new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(320f, 80f));
        GameObject icon = Child(oranges.transform, "Icon");
        Place((RectTransform)icon.transform, new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(64f, 64f));
        ((RectTransform)icon.transform).pivot = new Vector2(1f, 0.5f);
        Img(icon, knob, new Color32(0xFF, 0x8C, 0x1A, 255));
        TMP_Text orangeText = Label(oranges.transform, "Count", "0", 60, TextAlignmentOptions.MidlineRight, font, outline);
        Stretch(orangeText.rectTransform, Vector2.zero, new Vector2(-80f, 0f));
        orangeText.fontStyle = FontStyles.Bold;

        // tuşlar: portakalın üstünde, küçük
        TMP_Text keys = Label(canvas, "KeysHint", "[E] basılı tut: topla  ·  Sol tık: at  ·  Shift: koş  ·  [M] harita", 24, TextAlignmentOptions.MidlineRight, font, outline);
        Place(keys.rectTransform, new Vector2(1f, 0f), new Vector2(-40f, 122f), new Vector2(900f, 40f));
        keys.color = new Color(1f, 1f, 1f, 0.8f);

        // nişangâh
        TMP_Text cross = Label(canvas, "Crosshair", "+", 46, TextAlignmentOptions.Center, font, outline);
        Place(cross.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        cross.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        // ağaç ipucu: ortanın altında, doluluk çubuklu
        GameObject prompt = Child(canvas, "Prompt");
        Place((RectTransform)prompt.transform, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(620f, 84f));
        ((RectTransform)prompt.transform).pivot = new Vector2(0.5f, 0f);
        Img(prompt, ui, new Color(0f, 0f, 0f, 0.6f)).type = Image.Type.Sliced;
        TMP_Text promptText = Label(prompt.transform, "Text", "[E] basılı tut · 9 portakal", 32, TextAlignmentOptions.Center, font, outline);
        Stretch(promptText.rectTransform, new Vector2(0f, 10f), Vector2.zero);
        GameObject pfill = Child(prompt.transform, "Fill");
        RectTransform prt = (RectTransform)pfill.transform;   // altta 8 px şerit; genişliğini Map9Hud verir
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = Vector2.zero;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = new Vector2(0f, 8f);
        Img(pfill, null, new Color32(0xFF, 0x8C, 0x1A, 255));

        // mesaj (ölüm): ortada büyük
        TMP_Text message = Label(canvas, "MessageText", "Öldün!", 90, TextAlignmentOptions.Center, font, outline);
        Place(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1500f, 400f));
        message.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        message.fontStyle = FontStyles.Bold;

        // eski HUD yazıları: puan sol üst, süre üst orta (biraz genişler)
        Transform time = canvas.Find("TimeText");
        ((RectTransform)time).sizeDelta = new Vector2(460f, 80f);

        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("healthFill").objectReferenceValue = frt;
        so.FindProperty("healthFillImage").objectReferenceValue = fillImg;
        so.FindProperty("healthText").objectReferenceValue = healthText;
        so.FindProperty("healthColors").gradientValue = g;
        so.FindProperty("hurtOverlay").objectReferenceValue = hurtImg;
        so.FindProperty("orangeText").objectReferenceValue = orangeText;
        so.FindProperty("prompt").objectReferenceValue = prompt;
        so.FindProperty("promptText").objectReferenceValue = promptText;
        so.FindProperty("promptFill").objectReferenceValue = prt;
        so.FindProperty("messageText").objectReferenceValue = message;
        so.ApplyModifiedProperties();
        return hud;
    }

    // mini harita: sağ üstte, dalga yazısının altında — M ile açılır
    private static void SetupMinimap(Transform canvas, Transform player, Transform exit)
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        Material outline = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Outline.mat");
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        Transform old = canvas.Find("Minimap");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject root = Child(canvas, "Minimap");
        Stretch((RectTransform)root.transform);
        Map9Minimap map = root.AddComponent<Map9Minimap>();

        GameObject panel = Child(root.transform, "Panel");
        Place((RectTransform)panel.transform, new Vector2(1f, 1f), new Vector2(-40f, -130f), new Vector2(340f, 340f));
        Img(panel, knob, new Color32(0x1C, 0x1F, 0x26, 235));   // çerçeve

        GameObject circle = Child(panel.transform, "Circle");
        RectTransform crt = (RectTransform)circle.transform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
        crt.anchoredPosition = Vector2.zero;
        crt.sizeDelta = new Vector2(316f, 316f);
        Img(circle, knob, Color.black);
        circle.AddComponent<Mask>().showMaskGraphic = true;

        GameObject mapGo = Child(circle.transform, "Map");
        RectTransform mrt = (RectTransform)mapGo.transform;
        mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f);
        RawImage raw = mapGo.AddComponent<RawImage>();
        raw.raycastTarget = false;

        // oyuncu: ortada turuncu nokta, burnu yukarı (baktığın yön)
        GameObject me = Child(circle.transform, "Player");
        RectTransform me_rt = (RectTransform)me.transform;
        me_rt.anchorMin = me_rt.anchorMax = me_rt.pivot = new Vector2(0.5f, 0.5f);
        me_rt.sizeDelta = new Vector2(18f, 18f);
        Img(me, knob, new Color32(0xFF, 0x8C, 0x1A, 255));
        GameObject nose = Child(me.transform, "Nose");
        RectTransform nrt = (RectTransform)nose.transform;
        nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f);
        nrt.pivot = new Vector2(0.5f, 0f);
        nrt.sizeDelta = new Vector2(5f, 12f);
        Img(nose, null, new Color32(0xFF, 0x8C, 0x1A, 255));

        // çıkış: kenarda yeşil "Ç"
        GameObject ex = Child(circle.transform, "Exit");
        RectTransform ert = (RectTransform)ex.transform;
        ert.anchorMin = ert.anchorMax = ert.pivot = new Vector2(0.5f, 0.5f);
        ert.sizeDelta = new Vector2(28f, 28f);
        Img(ex, knob, new Color32(0x3C, 0xD0, 0x5A, 255));
        TMP_Text ec = Label(ex.transform, "Text", "Ç", 20, TextAlignmentOptions.Center, font, outline);
        Stretch(ec.rectTransform);
        ec.fontStyle = FontStyles.Bold;

        TMP_Text hint = Label(panel.transform, "Hint", "[M] kapat", 20, TextAlignmentOptions.Center, font, outline);
        Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -30f), new Vector2(300f, 30f));
        hint.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        SerializedObject so = new SerializedObject(map);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("circle").objectReferenceValue = crt;
        so.FindProperty("mapImage").objectReferenceValue = raw;
        so.FindProperty("exitMarker").objectReferenceValue = ert;
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("exit").objectReferenceValue = exit;
        so.FindProperty("halfSize").floatValue = Half;
        so.ApplyModifiedProperties();
    }

    // Hafta 10'un tebrik ekranı → bilgi ekranı (döküman 2.6): havai fişek ve fanfar kalır, kart büyür, düğme "Devam"
    private static void SetupInfoPanel(Transform canvas)
    {
        Transform panel = canvas.Find("WinPanel");
        Transform card = panel.Find("Card");
        ((RectTransform)card).sizeDelta = new Vector2(1100f, 860f);
        Transform title = card.Find("TitleText");
        ((RectTransform)title).anchoredPosition = new Vector2(0f, 340f);
        title.GetComponent<TMP_Text>().text = "SEVİYE 9 TAMAM!";
        Transform msg = card.Find("MessageText");
        ((RectTransform)msg).anchoredPosition = new Vector2(0f, 250f);
        ((RectTransform)msg).sizeDelta = new Vector2(1000f, 70f);
        TMP_Text mt = msg.GetComponent<TMP_Text>();
        mt.text = "Muhafız Kalesi'nden çıktın!";
        mt.fontSize = 44;
        Transform score = card.Find("ScoreText");
        ((RectTransform)score).anchoredPosition = new Vector2(0f, -10f);
        ((RectTransform)score).sizeDelta = new Vector2(1000f, 440f);
        TMP_Text st = score.GetComponent<TMP_Text>();
        st.fontSize = 34;
        st.color = Color.white;
        st.text = "Süre 4:12 · Par 15:36\nCanavar 7/15 · Ağaç 10/16\n\nTamamlama +1.400\nSüre bonusu +2.052\nCanavar puanı +1.700\nSeviye puanı 5.152 · Toplam 5.152\n\nSeviye 10'a giden portakal: 23";
        Transform ok = card.Find("OkButton");
        ((RectTransform)ok).anchoredPosition = new Vector2(0f, -350f);
        ok.GetComponentInChildren<TMP_Text>().text = "Devam";
    }

    // ---------- 9) seviye yöneticisi ----------

    private static void SetupRound(Scene scene, Transform canvas, GameObject player)
    {
        Map9Round round = FindRoot(scene, "Round_09").GetComponent<Map9Round>();
        SerializedObject so = new SerializedObject(round);
        so.FindProperty("parTime").floatValue = 936f;
        so.FindProperty("scoreText").objectReferenceValue = canvas.Find("ScoreText").GetComponent<TMP_Text>();
        so.FindProperty("timeText").objectReferenceValue = canvas.Find("TimeText").GetComponent<TMP_Text>();
        so.FindProperty("levelComplete").objectReferenceValue = canvas.Find("WinPanel").GetComponent<Map9LevelComplete>();
        so.FindProperty("waves").objectReferenceValue = FindRoot(scene, "Waves_09").GetComponent<Map9WaveSpawner>();
        so.FindProperty("player").objectReferenceValue = player;
        so.ApplyModifiedProperties();
        canvas.Find("ScoreText").GetComponent<TMP_Text>().text = "Puan 0";
        canvas.Find("TimeText").GetComponent<TMP_Text>().text = "0:00 / 15:36";

        Map9ExitZone exit = FindRoot(scene, "Exit_09").GetComponent<Map9ExitZone>();
        SetRef(exit, "round", round);
    }

    // ---------- doğrulama ----------

    private static string Check(Scene scene, Transform player)
    {
        string report = "";
        // dış ölçü
        Bounds b = new Bounds();
        bool first = true;
        foreach (string n in new[] { "WALL", "WALL_DIS" })
            foreach (Renderer r in FindRoot(scene, n).GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
        report += "Dış ölçü: " + b.size.x.ToString("0.0") + " × " + b.size.z.ToString("0.0") + " m (hedef 101.4)\n";

        // canavarlar
        Map9Monster[] monsters = Object.FindObjectsByType<Map9Monster>();
        int waves = FindRoot(scene, "Waves_09").GetComponent<Map9WaveSpawner>().TotalCount();
        int[] byKind = new int[5];
        foreach (Map9Monster m in monsters) byKind[(int)m.Kind]++;
        byKind[(int)Map9MonsterKind.Yarasa] += waves;
        report += "Canavar: " + (monsters.Length + waves) + " (hedef 15) — Diken " + byKind[0] + "/3 · Yarasa " + byKind[1] + "/5 · Tilki " + byKind[2] + "/3 · Golem " + byKind[3] + "/3 · Muhafız " + byKind[4] + "/1\n";

        // ağaçlar
        Map9FruitTree[] trees = Object.FindObjectsByType<Map9FruitTree>();
        int total = 0;
        foreach (Map9FruitTree t in trees) total += new SerializedObject(t).FindProperty("amount").intValue;
        report += "Ağaç: " + trees.Length + " (hedef 16) · portakal " + total + " (hedef 137)\n";

        // NavMesh: başlangıçtan çıkışa yol, canavarlar ve noktalar mavide mi
        NavMeshPath path = new NavMeshPath();
        NavMesh.CalculatePath(player.position, ExitPos, NavMesh.AllAreas, path);
        float length = 0f;
        for (int k = 1; k < path.corners.Length; k++) length += Vector3.Distance(path.corners[k - 1], path.corners[k]);
        report += path.status == NavMeshPathStatus.PathComplete
            ? "Başlangıçtan çıkışa yol: " + length.ToString("0") + " m ✓\n"
            : "⚠ Başlangıçtan çıkışa NavMesh yolu yok!\n";
        foreach (Map9Monster m in monsters)
            if (!NavMesh.SamplePosition(m.transform.position, out _, 1.5f, NavMesh.AllAreas)) report += "⚠ " + m.name + " mavinin dışında\n";
        foreach (Vector3 p in Gates)
            if (!NavMesh.SamplePosition(p, out _, 1f, NavMesh.AllAreas)) report += "⚠ kapı " + p + " mavinin dışında\n";
        if (!report.Contains("⚠")) report += "Bütün canavarlar ve kapılar mavide ✓";
        return report;
    }

    // ---------- yardımcılar ----------

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root.transform;
        return null;
    }

    // her çalışmada baştan kurulan kök: varsa içi boşaltılır
    private static GameObject Rebuild(Scene scene, string name)
    {
        Transform t = FindRoot(scene, name);
        if (t == null)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Map9 " + name);
            return go;
        }
        for (int k = t.childCount - 1; k >= 0; k--) Object.DestroyImmediate(t.GetChild(k).gameObject);
        return t.gameObject;
    }

    private static void Move(Scene scene, string name, Vector3 position)
    {
        Transform t = FindRoot(scene, name);
        if (t == null) { Debug.LogWarning(name + " bulunamadı"); return; }
        Undo.RecordObject(t, "Map9 " + name);
        t.position = position;
    }

    private static void Face(Scene scene, string name, float yaw)
    {
        Transform t = FindRoot(scene, name);
        if (t != null) t.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private static AudioClip Clip(string file)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/" + file);
    }

    // URP Lit malzeme: varsa onu, yoksa canavar malzemesinin kopyası
    private static Material Mat(string name, Color color, bool glow)
    {
        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Material source = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M9_Canavar.mat");
        m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        if (glow)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 1.5f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static GameObject Child(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) return t.gameObject;
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, "Map9 " + name);
        return go;
    }

    private static Image Img(GameObject go, Sprite sprite, Color color)
    {
        Image img = go.GetComponent<Image>();
        if (img == null) img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text Label(Transform parent, string name, string text, float size, TextAlignmentOptions align, TMP_FontAsset font, Material outline)
    {
        GameObject go = Child(parent, name);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        if (outline != null) tmp.fontSharedMaterial = outline;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void Stretch(RectTransform rt)
    {
        Stretch(rt, Vector2.zero, Vector2.zero);
    }

    private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = min;
        rt.offsetMax = max;
    }

    private static void SetArray(SerializedProperty prop, Object[] items)
    {
        prop.arraySize = items.Length;
        for (int k = 0; k < items.Length; k++) prop.GetArrayElementAtIndex(k).objectReferenceValue = items[k];
    }

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
