using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Map4 · Final kurallar (Portakalcik_Oyun_Tasarimi.md, Seviye 4 "Artı Kesişim"):
// ölçek 1.6x → dış ölçü sabit 62.4 × 62.4 m (20 × 20 hücre, hücre 3.12 m), duvar 3.5 m,
// 3 Diken + 2 Yarasa + 2 Tilki, 5 portakal ağacı (toplam 32), kapı / limon / mandalina yok.
// Eski haritanın duvar, yol, ağaç, kapı ve canavarlarını silip yenisini kurar; Player ve Exit
// (üzerlerindeki bütün haftalık ayarlarla) yeni yerlerine taşınır. İki kez çalışsa da bozmaz.
public static class M4FinalMapSetup
{
    internal const float Cell = M4MapData.Cell;
    private const float WallHeight = 3.5f;
    internal static string[] Map => M4MapData.Map;   // harita oyun sırasında da lazım (canavar yol bulma): M4MapData'da

    // Ağaç verimleri (satır, sütun) → portakal. (7,15) Diken (5,14)'ün arkasında: 3 + 2 = 5.
    private static readonly Dictionary<Vector2Int, int> TreeYields = new Dictionary<Vector2Int, int>
    {
        { new Vector2Int(7, 15), 5 },
        { new Vector2Int(1, 13), 7 },
        { new Vector2Int(7, 5), 7 },
        { new Vector2Int(13, 3), 7 },
        { new Vector2Int(11, 15), 6 },
    };
    private static readonly Vector2Int GuardedTree = new Vector2Int(7, 15);

    private const string Dir = "Assets/Map4ACM/";

    [MenuItem("Tools/Map4/Final Harita Kur (Seviye 4)")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_4")
        {
            EditorUtility.DisplayDialog("Final Harita", "Play modundan çık ve Map_4 sahnesini aç.", "Tamam");
            return;
        }

        GameObject generated = GameObject.Find("LevelBuilder/GeneratedMap");
        M4PlayerMove player = Object.FindAnyObjectByType<M4PlayerMove>();
        M4FinishZone exit = Object.FindAnyObjectByType<M4FinishZone>();
        GameObject wallPrefab = Load("wallPrefab"), pathPrefab = Load("pathPrefab"), treePrefab = Load("portakalPrefab");
        GameObject dikenPrefab = Load("dikenBocegiPrefab"), tilkiPrefab = Load("ormanTilkisiPrefab");
        if (generated == null || player == null || exit == null || wallPrefab == null || pathPrefab == null
            || treePrefab == null || dikenPrefab == null || tilkiPrefab == null)
        {
            EditorUtility.DisplayDialog("Final Harita", "GeneratedMap, Player, Exit veya Map4ACM prefab'larından biri bulunamadı.", "Tamam");
            return;
        }

        Undo.SetCurrentGroupName("Map4 Final Harita Kur");
        int undoGroup = Undo.GetCurrentGroup();

        // a. canavar şablonu: haftalık ayarları (süzülme, çarpma sesi, sarsıntı) yeni canavarlara kopyalanır
        M4Hazard hazardTemplate = generated.GetComponentInChildren<M4Hazard>(true);
        GameObject template = hazardTemplate != null ? Object.Instantiate(hazardTemplate.gameObject) : null;
        if (template != null) template.hideFlags = HideFlags.HideAndDontSave;

        // b. eski harita parçalarını sil
        foreach (string group in new[] { "Walls", "Paths", "Doors", "Trees", "Enemies" })
        {
            Transform old = generated.transform.Find(group);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }
        Transform walls = Group(generated.transform, "Walls");
        Transform paths = Group(generated.transform, "Paths");
        Transform trees = Group(generated.transform, "Trees");
        Transform enemies = Group(generated.transform, "Enemies");
        GameObject yarasaPrefab = EnsureYarasaPrefab(dikenPrefab);
        int groundLayer = LayerMask.NameToLayer("Ground");

        // c. haritayı kur
        for (int row = 0; row < Map.Length; row++)
        {
            string[] cells = Map[row].Split(' ');
            for (int col = 0; col < cells.Length; col++)
            {
                string cell = cells[col];
                Vector3 pos = new Vector3(col * Cell, 0f, -row * Cell);
                string id = row + "_" + col;

                if (cell == "█")
                {
                    Spawn(wallPrefab, walls, "Wall_" + id, pos + Vector3.up * WallHeight / 2f, new Vector3(Cell, WallHeight, Cell));
                    continue;
                }

                GameObject path = Spawn(pathPrefab, paths, "Path_" + id, pos, new Vector3(Cell, 0.1f, Cell));
                if (groundLayer >= 0) path.layer = groundLayer;

                switch (cell)
                {
                    case "S":
                        Undo.RecordObject(player.transform, "Player taşı");
                        player.transform.SetPositionAndRotation(new Vector3(pos.x, player.transform.position.y, pos.z),
                                                                 Quaternion.Euler(0f, 180f, 0f));   // aşağıdaki koridora bakar
                        break;
                    case "E":
                        Undo.RecordObject(exit.transform, "Exit taşı");
                        exit.transform.position = new Vector3(pos.x, exit.transform.position.y, pos.z);
                        MoveExitZone(pos);
                        break;
                    case "p":
                        Vector2Int key = new Vector2Int(row, col);
                        GameObject tree = Spawn(treePrefab, trees, "Portakal_" + id, pos + Vector3.up * 1.25f, new Vector3(1.5f, 2.5f, 1.5f));
                        tree.GetComponent<Collider>().isTrigger = false;   // ağaç katı bir engel
                        M4OrangeTree orange = tree.AddComponent<M4OrangeTree>();
                        SerializedObject so = new SerializedObject(orange);
                        so.FindProperty("yield").intValue = TreeYields.TryGetValue(key, out int y) ? y : 5;
                        so.FindProperty("guarded").boolValue = key == GuardedTree;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        break;
                    case "1":
                        Enemy(dikenPrefab, enemies, template, "DikenBocegi_" + id, pos + Vector3.up * 0.25f, new Vector3(1f, 0.5f, 1.5f));
                        break;
                    case "2":
                        Enemy(yarasaPrefab, enemies, template, "GolgeYarasa_" + id, pos + Vector3.up * 1.5f, yarasaPrefab.transform.localScale);
                        break;
                    case "3":
                        Enemy(tilkiPrefab, enemies, template, "OrmanTilkisi_" + id, pos + Vector3.up * 0.5f, new Vector3(0.8f, 1f, 1.5f));
                        break;
                }
            }
        }
        if (template != null) Object.DestroyImmediate(template);

        // d. eski tur kuralları final oyunda yok: 90 sn geri sayım ve meyve taşıma pad'leri kapatılır (silinmez)
        foreach (string name in new[] { "Round", "FruitPads" })
        {
            GameObject go = GameObject.Find(name);
            if (go == null) continue;
            Undo.RecordObject(go, "Kapat");
            go.SetActive(false);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Map4 final harita kuruldu: 20×20 hücre (62.4 × 62.4 m), 7 canavar, 5 ağaç (32 portakal). Ctrl+S ile kaydet.");
    }

    private static GameObject Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(Dir + name + ".prefab");
    }

    private static Transform Group(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject Spawn(GameObject prefab, Transform parent, string name, Vector3 position, Vector3 scale)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        Undo.RegisterCreatedObjectUndo(go, name);
        return go;
    }

    private static void Enemy(GameObject prefab, Transform parent, GameObject template, string name, Vector3 position, Vector3 scale)
    {
        GameObject go = Spawn(prefab, parent, name, position, scale);
        Collider collider = go.GetComponentInChildren<Collider>();
        if (collider != null) collider.isTrigger = true;   // M4Hazard çarpmayı tetikleyiciyle algılar
        if (template == null) return;
        foreach (Component c in template.GetComponents<Component>())
        {
            if (c is Transform || c is MeshFilter || c is Renderer || c is Collider) continue;
            if (go.GetComponent(c.GetType()) != null) continue;
            UnityEditorInternal.ComponentUtility.CopyComponent(c);
            UnityEditorInternal.ComponentUtility.PasteComponentAsNew(go);
        }
    }

    private static void MoveExitZone(Vector3 exitPos)
    {
        foreach (M4CameraZone zone in Object.FindObjectsByType<M4CameraZone>(FindObjectsInactive.Include))
        {
            Undo.RecordObject(zone.transform, "ExitZone taşı");
            zone.transform.position = new Vector3(exitPos.x, zone.transform.position.y, exitPos.z);
        }
    }

    // Map4ACM'de yarasa yoktu: Diken'in "Enemy" malzemesiyle gövde + iki kanattan basit bir yarasa.
    private static GameObject EnsureYarasaPrefab(GameObject dikenPrefab)
    {
        string path = Dir + "golgeYarasaPrefab.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        Material material = dikenPrefab.GetComponent<Renderer>().sharedMaterial;
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "golgeYarasaPrefab";
        root.transform.localScale = new Vector3(0.35f, 0.3f, 0.5f);   // gövde
        root.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(root.GetComponent<BoxCollider>());
        BoxCollider hit = root.AddComponent<BoxCollider>();
        hit.size = new Vector3(1f / 0.35f, 1f, 1f);                   // kanatları da kapsayan 1 m genişlik
        hit.isTrigger = true;
        foreach (float side in new[] { -1f, 1f })
        {
            GameObject wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wing.name = side < 0 ? "WingL" : "WingR";
            Object.DestroyImmediate(wing.GetComponent<BoxCollider>());
            wing.GetComponent<Renderer>().sharedMaterial = material;
            wing.transform.SetParent(root.transform, false);
            wing.transform.localPosition = new Vector3(side * 1.05f, 0.1f, 0f);
            wing.transform.localScale = new Vector3(1.6f, 0.15f, 0.7f);
            wing.transform.localRotation = Quaternion.Euler(0f, 0f, side * -15f);
        }
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return saved;
    }
}
