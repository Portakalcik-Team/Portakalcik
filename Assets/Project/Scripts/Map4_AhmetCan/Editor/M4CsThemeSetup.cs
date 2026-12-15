using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Map4 · Tema (taktik nişancı oyunlarının havasında, özgün). Atmosfer: sisli, karanlık gece; ay 60°'de.
//   duvar: sıvalı taş · zemin: kumlu çakıl · koridorlarda kasa ve varil yığınları · açık çöl gökyüzü, sıcak güneş, tozlu sis
//   oyuncu: kask, gözlük, maske, yelek ve sırt çantalı taktik asker (Player/Visual altında, W09 animasyonları çalışmaya devam eder)
// Dokular ve modeller Poly Haven'dan (CC0), bkz. Assets/Map4ACM/CS_Tema/KAYNAKLAR.txt. İki kez çalışsa da bozmaz.
public static class M4CsThemeSetup
{
    private const string Root = "Assets/Map4ACM/CS_Tema/";
    private const float Cell = M4FinalMapSetup.Cell;

    [MenuItem("Tools/Map4/Çöl Teması Uygula")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_4")
        {
            EditorUtility.DisplayDialog("Çöl Teması", "Play modundan çık ve Map_4 sahnesini aç.", "Tamam");
            return;
        }
        GameObject generated = GameObject.Find("LevelBuilder/GeneratedMap");
        GameObject player = GameObject.Find("Player");
        if (generated == null || player == null || generated.transform.Find("Walls") == null)
        {
            EditorUtility.DisplayDialog("Çöl Teması", "Önce Tools → Map4 → Final Harita Kur çalıştırılmalı.", "Tamam");
            return;
        }

        Undo.SetCurrentGroupName("Map4 Çöl Teması");
        int undoGroup = Undo.GetCurrentGroup();

        // a. duvar: Viking Village ev kaplaması (yatay tahta) · zemin: Realistic Terrain Textures, dallı toprak (Ground003)
        Material wall = EnsureMaterial("M4_Duvar_VikingAhsap", "Viking/wood_tiled_02", new Vector2(3f, 3.36f));   // doku ~1 m'de bir tekrar: tahtalar ~20 cm
        Material floor = EnsureMaterial("M4_Zemin_DalliToprak", "Terrain/Ground003", new Vector2(1.2f, 1.2f));      // ~2.6 m'de bir tekrar
        foreach (string group in new[] { "Walls", "SoftWalls" }) Paint(generated.transform.Find(group), wall);
        foreach (string group in new[] { "Paths", "Floor" }) Paint(generated.transform.Find(group), floor);

        // b. koridorlara kasa ve varil yığınları
        Transform oldProps = generated.transform.Find("Props");
        if (oldProps != null) Undo.DestroyObjectImmediate(oldProps.gameObject);
        GameObject props = new GameObject("Props");
        Undo.RegisterCreatedObjectUndo(props, "Props");
        props.transform.SetParent(generated.transform, false);
        int count = PlaceProps(props.transform);

        // c. gökyüzü, güneş, sis
        SetupAtmosphere();

        // d. oyuncu: taktik asker (ana karakter kurulduysa dokunma)
        Transform visual = player.transform.Find("Visual");
        if (visual != null && visual.Find("Karakter") == null) BuildSoldier(visual);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Map4 çöl teması uygulandı: duvar/zemin dokuları, " + count + " kasa-varil yığını, gökyüzü ve taktik asker. Ctrl+S ile kaydet.");
    }

    // ---------- Malzemeler ----------

    // texture: Textures/ altında ortak ad; <ad>_renk.jpg, <ad>_normal.png, <ad>_golge.png
    private static Material EnsureMaterial(string name, string texture, Vector2 tiling)
    {
        string dir = Root + "Materials";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Materials");
        string path = dir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + texture + "_renk.jpg");
        Texture2D occlusion = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + texture + "_golge.png");
        string normalPath = Root + "Textures/" + texture + "_normal.png";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (importer != null && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

        mat.SetTexture("_BaseMap", albedo);
        mat.SetTextureScale("_BaseMap", tiling);
        mat.SetColor("_BaseColor", Color.white);
        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (occlusion != null)
        {
            mat.SetTexture("_OcclusionMap", occlusion);
            mat.EnableKeyword("_OCCLUSIONMAP");
        }
        mat.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void Paint(Transform group, Material material)
    {
        if (group == null) return;
        foreach (Renderer r in group.GetComponentsInChildren<Renderer>(true))   // gizlenmiş eski küpler de
        {
            Undo.RecordObject(r, "Malzeme");
            r.sharedMaterial = material;
        }
    }

    // ---------- Kasa ve variller ----------

    // Duvar dibindeki boş koridor hücrelerine, birbirinden uzak, geçişi kapatmayan yığınlar koyar.
    private static int PlaceProps(Transform parent)
    {
        string[][] map = new string[M4FinalMapSetup.Map.Length][];
        for (int r = 0; r < map.Length; r++) map[r] = M4FinalMapSetup.Map[r].Split(' ');

        List<Vector2Int> placed = new List<Vector2Int>();
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };   // (satır, sütun) farkı: x = sütun, y = satır
        int index = 0;
        for (int row = 1; row < map.Length - 1; row++)
            for (int col = 1; col < map[row].Length - 1; col++)
            {
                if (map[row][col] != "." || row == 9 || col == 9) continue;   // artının ana yolu temiz kalsın
                if (Near(map, row, col)) continue;                            // giriş, çıkış, ağaç ve canavar yanında değil
                bool far = true;
                foreach (Vector2Int p in placed) if (Mathf.Abs(p.x - col) + Mathf.Abs(p.y - row) < 5) far = false;
                if (!far) continue;

                Vector2Int? wallDir = null;
                foreach (Vector2Int d in dirs)
                    if (map[row + d.y][col + d.x] == "█") { wallDir = d; break; }
                if (wallDir == null) continue;

                placed.Add(new Vector2Int(col, row));
                Vector3 center = new Vector3(col * Cell, 0f, -row * Cell);
                Vector3 toWall = new Vector3(wallDir.Value.x, 0f, -wallDir.Value.y);   // haritada satır aşağı = dünyada -z
                BuildCluster(parent, "Props_" + row + "_" + col, center + toWall * (Cell / 2f), -toWall, index++);
            }
        return placed.Count;
    }

    private static bool Near(string[][] map, int row, int col)
    {
        for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
            {
                string c = map[row + dr][col + dc];
                if (c != "." && c != "█") return true;
            }
        return false;
    }

    // Yığın: yerel x duvara paralel, yerel z koridora doğru; arkası duvara dayalı.
    private static void BuildCluster(Transform parent, string name, Vector3 wallFace, Vector3 intoCorridor, int variant)
    {
        GameObject cluster = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(cluster, name);
        cluster.transform.SetParent(parent, false);

        GameObject military = Model("wooden_military_crate"), crate = Model("wooden_crate_01");
        GameObject ammo = Model("old_military_crate"), barrels = Model("wooden_barrels_01");
        switch (variant % 4)
        {
            case 0:   // iki katlı askeri sandık
                Item(cluster.transform, military, null, 1.3f, -0.2f, 0f, 3f);
                Item(cluster.transform, military, null, 1.3f, -0.15f, 0.6f, -6f);
                break;
            case 1:   // büyük kasa + varil
                Item(cluster.transform, crate, null, 1.8f, -0.4f, 0f, 2f);
                Item(cluster.transform, barrels, "wooden_barrels_01_barrel01", 1.15f, 0.75f, 0f, 0f);
                break;
            case 2:   // iki varil
                Item(cluster.transform, barrels, "wooden_barrels_01_barrel01", 1.15f, -0.45f, 0f, 0f);
                Item(cluster.transform, barrels, "wooden_barrels_01_barrel02", 1.15f, 0.45f, 0f, 20f);
                break;
            default:  // büyük kasa üstünde cephane sandıkları
                Item(cluster.transform, crate, null, 1.8f, 0f, 0f, -3f);
                Item(cluster.transform, ammo, null, 0.8f, 0f, 0.63f, 5f);
                break;
        }

        // yığının tamamı için tek çarpışma kutusu (yerel uzayda, duvardan önce hesaplanır)
        Bounds b = LocalBounds(cluster.transform);
        BoxCollider box = cluster.AddComponent<BoxCollider>();
        box.center = b.center;
        box.size = b.size;

        cluster.transform.SetPositionAndRotation(wallFace, Quaternion.LookRotation(intoCorridor));
    }

    private static GameObject Model(string name)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + name + "/" + name + "_1k.fbx");
    }

    // keepChild: modelden sadece bu parça kalsın (ör. varil grubundan tek varil)
    private static void Item(Transform cluster, GameObject model, string keepChild, float scale, float x, float y, float yaw)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(model, cluster);
        if (keepChild != null)
        {
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            List<GameObject> others = new List<GameObject>();
            foreach (Transform child in go.transform)
                if (child.name != keepChild) others.Add(child.gameObject);
            foreach (GameObject other in others) Object.DestroyImmediate(other);
        }
        go.transform.localScale = Vector3.one * scale;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localPosition = Vector3.zero;

        // tabanı y'ye, arkası duvara (z = 0.05), ortası x'e otursun
        Bounds b = LocalBounds(go.transform, cluster);
        go.transform.localPosition = new Vector3(x - b.center.x, y - b.min.y, 0.05f - b.min.z);
    }

    private static Bounds LocalBounds(Transform t, Transform space = null)
    {
        if (space == null) space = t;
        Renderer[] renderers = t.GetComponentsInChildren<Renderer>();
        Bounds result = new Bounds();
        bool first = true;
        foreach (Renderer r in renderers)
        {
            Bounds wb = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = wb.center + Vector3.Scale(wb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 local = space.InverseTransformPoint(corner);
                if (first) { result = new Bounds(local, Vector3.zero); first = false; }
                else result.Encapsulate(local);
            }
        }
        return result;
    }

    // ---------- Atmosfer: sisli, karanlık gece ----------

    private const float Visibility = 3f * Cell;   // oyuncu en fazla 3 blok (≈ 9.4 m) ileriyi görür
    internal static Color FogColor = new Color(0.30f, 0.25f, 0.10f);
    private const float AmbientFromFog = 1.1f;   // gölgedeki yüzeylerin aydınlığı (sis rengine oranla)   // kükürt sarısı gece pusu; gökyüzü ve ortam ışığı da bundan türer

    [MenuItem("Tools/Map4/Gece Atmosferi Uygula")]
    public static void RunNight()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "Map_4")
        {
            EditorUtility.DisplayDialog("Gece", "Play modundan çık ve Map_4 sahnesini aç.", "Tamam");
            return;
        }
        Undo.SetCurrentGroupName("Map4 Gece");
        SetupAtmosphere();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Map4 gece atmosferi uygulandı: ay 60°, sis " + Visibility.ToString("0.0") + " m. Ctrl+S ile kaydet.");
    }

    private static void SetupAtmosphere()
    {
        // gökyüzü: sis kubbesi. URP'de sis gökyüzünü örtmez; gökyüzü sis renginde olunca duvarların üstünden de
        // uzak görünmez. Ay (M4_Ay, sissiz) bu pusun içinden hâleli parlar. Yıldızlı gece dokusu (rogland_clear_night)
        // projede duruyor: sisi kaldırmak istersen _MainTex'e onu koy.
        string skyPath = Root + "Materials/M4_Gokyuzu.mat";
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Panoramic"));
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture>(Root + "Sky/sis_kubbesi.png"));
        sky.SetFloat("_Exposure", 1f);
        sky.SetColor("_Tint", FogColor * 0.5f);   // doku gri (ufuk = beyaz); Panoramic'te 0.5 = renk olduğu gibi, yani ufuk = sis rengi
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;

        // karanlık: ay ışığı dışında neredeyse hiç ışık yok, gölgede kalan koridor kapkara
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        // pus gölgeleri de kendi rengine boyar; gölgedeki duvar simsiyah kalmasın, üstündeki sisle aynı tonda okunsun
        RenderSettings.ambientSkyColor = FogColor * AmbientFromFog;
        RenderSettings.ambientEquatorColor = FogColor * (AmbientFromFog * 0.75f);
        RenderSettings.ambientGroundColor = FogColor * (AmbientFromFog * 0.35f);
        RenderSettings.reflectionIntensity = 0.2f;

        // sis: 3 m'de başlar, 3 blokta (≈ 9.4 m) her şeyi kapatır
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = FogColor;
        RenderSettings.fogStartDistance = 3f;
        RenderSettings.fogEndDistance = Visibility;

        // ay ışığı: zeminden 60° yukarıda; 3.5 m'lik duvarlar koridora ~2 m gölge düşürür
        Light moon = null;
        foreach (Light light in Object.FindObjectsByType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            Undo.RecordObject(light, "Ay ışığı");
            Undo.RecordObject(light.transform, "Ay ışığı");
            light.color = new Color(1f, 0.88f, 0.62f);   // sıcak, pusun sarısına uyan ay ışığı
            light.intensity = 0.55f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 1f;
            light.transform.rotation = Quaternion.Euler(60f, -35f, 0f);
            RenderSettings.sun = light;
            moon = light;
        }
        if (moon != null) EnsureMoonDisk();
        EnsureFogCeiling();
        DynamicGI.UpdateEnvironment();
    }

    // Gökyüzünde ay diski: ışığın geldiği yönde, sisten etkilenmeyen parlak bir quad (M4Moon her karede yerleştirir)
    private const float MoonGlow = 2.2f;

    private static void EnsureMoonDisk()
    {
        string matPath = Root + "Materials/M4_Ay.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Map4/Ay (sissiz)"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Sky/ay.png"));
        mat.SetColor("_Color", new Color(MoonGlow, MoonGlow * 0.95f, MoonGlow * 0.85f, 1f));   // sis tavanının arkasından da seçilsin
        EditorUtility.SetDirty(mat);

        GameObject disk = GameObject.Find("Ay");
        if (disk == null)
        {
            disk = GameObject.CreatePrimitive(PrimitiveType.Quad);
            disk.name = "Ay";
            Object.DestroyImmediate(disk.GetComponent<Collider>());
            Undo.RegisterCreatedObjectUndo(disk, "Ay");
            disk.AddComponent<M4Moon>();
        }
        MeshRenderer r = disk.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // Sis tavanı: duvar boyunun (3.5 m) hemen altından başlayan üst üste pus katmanları. Yukarı bakınca gökyüzü değil
    // kapalı, dalgalanan sis görünür; duvar tepeleri sise gömülür, ay katmanların arkasından soluk parlar.
    private static readonly float[] CeilingHeights = { 3.4f, 4.0f, 4.7f, 5.5f, 6.5f };
    private const float CeilingAlpha = 0.2f;    // katman başına yoğunluk; 5 katman üst üste ~%67 kapatır, ay arkadan seçilir

    private static void EnsureFogCeiling()
    {
        string matPath = Root + "Materials/M4_SisTavani.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Map4/Sis Tavani"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.SetTexture("_NoiseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Sky/sis_bulut.png"));
        mat.SetTextureScale("_NoiseMap", new Vector2(8f, 8f));   // 160 m'lik katmanda ~20 m'de bir tekrar
        Color c = FogColor;
        c.a = CeilingAlpha;
        mat.SetColor("_Color", c);
        EditorUtility.SetDirty(mat);

        GameObject old = GameObject.Find("SisTavani");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject root = new GameObject("SisTavani");
        Undo.RegisterCreatedObjectUndo(root, "Sis tavanı");
        float size = M4MapData.Map.Length * Cell;
        Vector3 center = new Vector3(size * 0.5f - Cell * 0.5f, 0f, -(size * 0.5f - Cell * 0.5f));
        for (int i = 0; i < CeilingHeights.Length; i++)
        {
            GameObject layer = GameObject.CreatePrimitive(PrimitiveType.Quad);
            layer.name = "Katman_" + (i + 1);
            Object.DestroyImmediate(layer.GetComponent<Collider>());
            layer.transform.SetParent(root.transform, false);
            layer.transform.SetPositionAndRotation(center + Vector3.up * CeilingHeights[i], Quaternion.Euler(90f, i * 37f, 0f));
            layer.transform.localScale = new Vector3(160f, 160f, 1f);
            MeshRenderer r = layer.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    // ---------- Taktik asker ----------

    private static readonly Color Uniform = new Color(0.17f, 0.21f, 0.3f);    // lacivert üniforma
    private static readonly Color Vest = new Color(0.11f, 0.12f, 0.14f);      // siyah yelek
    private static readonly Color Pouch = new Color(0.2f, 0.21f, 0.2f);
    private static readonly Color Helmet = new Color(0.22f, 0.26f, 0.32f);
    private static readonly Color Black = new Color(0.06f, 0.06f, 0.07f);
    private static readonly Color Pad = new Color(0.32f, 0.33f, 0.34f);

    private static void BuildSoldier(Transform visual)
    {
        if (visual == null) return;
        Transform old = visual.Find("Soldier");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        foreach (string name in new[] { "Body", "Nose" })   // eski küp gövde: silinmez, gizlenir (W09 kurulumu bozulmasın)
        {
            Transform t = visual.Find(name);
            if (t == null) continue;
            Undo.RecordObject(t.gameObject, "Gizle");
            t.gameObject.SetActive(false);
        }

        GameObject soldier = new GameObject("Soldier");
        Undo.RegisterCreatedObjectUndo(soldier, "Soldier");
        soldier.transform.SetParent(visual, false);
        Transform s = soldier.transform;
        Dictionary<Color, Material> mats = new Dictionary<Color, Material>();

        // Visual'ın orijini ayak hizasında; boy ≈ 1.9 m (oyuncunun 2 m'lik kutusuna sığar)
        foreach (float side in new[] { -1f, 1f })
        {
            Part(s, mats, PrimitiveType.Cube, "Bot", new Vector3(side * 0.13f, 0.07f, 0.04f), new Vector3(0.2f, 0.14f, 0.32f), Black);
            Part(s, mats, PrimitiveType.Capsule, "Bacak", new Vector3(side * 0.13f, 0.56f, 0f), new Vector3(0.2f, 0.42f, 0.2f), Uniform);
            Part(s, mats, PrimitiveType.Cube, "Dizlik", new Vector3(side * 0.13f, 0.5f, 0.1f), new Vector3(0.16f, 0.16f, 0.06f), Pad);
            Part(s, mats, PrimitiveType.Capsule, "Kol", new Vector3(side * 0.33f, 1.27f, 0.03f), new Vector3(0.15f, 0.3f, 0.15f), Uniform);
            Part(s, mats, PrimitiveType.Cube, "Omuzluk", new Vector3(side * 0.31f, 1.5f, 0f), new Vector3(0.18f, 0.1f, 0.22f), Vest);
            Part(s, mats, PrimitiveType.Sphere, "Eldiven", new Vector3(side * 0.34f, 0.96f, 0.05f), Vector3.one * 0.13f, Black);
        }
        Part(s, mats, PrimitiveType.Cube, "Kemer", new Vector3(0f, 0.98f, 0f), new Vector3(0.46f, 0.12f, 0.27f), Black);
        Part(s, mats, PrimitiveType.Cube, "Govde", new Vector3(0f, 1.28f, 0f), new Vector3(0.48f, 0.52f, 0.28f), Uniform);
        Part(s, mats, PrimitiveType.Cube, "Yelek", new Vector3(0f, 1.3f, 0f), new Vector3(0.52f, 0.42f, 0.34f), Vest);
        for (int i = -1; i <= 1; i++)
            Part(s, mats, PrimitiveType.Cube, "Cep", new Vector3(i * 0.15f, 1.2f, 0.19f), new Vector3(0.12f, 0.14f, 0.06f), Pouch);
        Part(s, mats, PrimitiveType.Cube, "Telsiz", new Vector3(-0.2f, 1.42f, 0.18f), new Vector3(0.06f, 0.12f, 0.04f), Black);
        Part(s, mats, PrimitiveType.Cube, "Canta", new Vector3(0f, 1.33f, -0.24f), new Vector3(0.36f, 0.4f, 0.16f), Pouch);
        Part(s, mats, PrimitiveType.Cylinder, "Boyun", new Vector3(0f, 1.6f, 0f), new Vector3(0.14f, 0.05f, 0.14f), Black);
        Part(s, mats, PrimitiveType.Sphere, "Bas", new Vector3(0f, 1.74f, 0f), new Vector3(0.28f, 0.3f, 0.28f), Black);   // yüz maskesi
        Part(s, mats, PrimitiveType.Sphere, "Kask", new Vector3(0f, 1.8f, -0.01f), new Vector3(0.34f, 0.26f, 0.36f), Helmet);
        Part(s, mats, PrimitiveType.Cube, "KaskSiperi", new Vector3(0f, 1.8f, 0.15f), new Vector3(0.3f, 0.05f, 0.08f), Helmet);
        Part(s, mats, PrimitiveType.Cube, "Gozluk", new Vector3(0f, 1.75f, 0.13f), new Vector3(0.22f, 0.07f, 0.05f), new Color(0.15f, 0.2f, 0.18f));
        Part(s, mats, PrimitiveType.Cube, "GeceGorusYuvasi", new Vector3(0f, 1.87f, 0.16f), new Vector3(0.07f, 0.06f, 0.05f), Black);
    }

    private static void Part(Transform parent, Dictionary<Color, Material> mats, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());   // çarpışmayı oyuncunun kendi kutusu yapar
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = SoldierMaterial(mats, color);
    }

    private static Material SoldierMaterial(Dictionary<Color, Material> cache, Color color)
    {
        if (cache.TryGetValue(color, out Material m)) return m;
        string path = Root + "Materials/M4_Asker_" + ColorUtility.ToHtmlStringRGB(color) + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(m, path);
        }
        cache[color] = m;
        return m;
    }
}
