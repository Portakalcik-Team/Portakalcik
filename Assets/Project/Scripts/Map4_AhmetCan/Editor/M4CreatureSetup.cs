using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Map4 · Canavar modelleri (Asset Store paketleri):
//   Diken Böceği  → Alien Bugs 05 (zırhlı böcek)
//   Gölge Yarasa  → Demon Horror Creature
//   Orman Tilkisi → Hungry Zombie / Mutant 1 (sırayla)
// Canavarın oyun nesnesi (çarpma alanı, M4Hazard, sarsıntı) aynen kalır; eski kutu gizlenir, model çocuk olarak eklenir.
// Paketlerin "Standard" malzemeleri URP Lit'e çevrilir (yoksa pembe görünür). İki kez çalışsa da bozmaz.
public static class M4CreatureSetup
{
    private const string Out = "Assets/Map4ACM/CS_Tema/Canavarlar";

    private class Kind
    {
        public string prefab, folder;
        public string idle, walk, run, attack;   // klip adları; null = yok (koşu yoksa yürüme hızlı oynar, saldırı yoksa koddan atılma)
        public float height;
        public float bulk = 1f;                  // boyun yanında en/derinlik ne kadar kalınlaşsın (heybet)
        public bool pose;                        // animasyonu yok: M4CreaturePose duruşu verir
        public int damageBase;                   // tasarım dökümanı 3.4: hasar = taban + (seviye − 1) × büyüme
        public float damageGrowth, attackInterval;
    }

    // Hasar ve saldırı aralığı oyundaki canavar türünden gelir (model değil): Diken, Yarasa, Tilki
    private static readonly Kind Bug = new Kind { prefab = "Assets/AlienBugProjectFree_PixeliusVita/Bug05_ArmoredEarwig/Prefabs/Bug05_ArmoredEarwig.prefab", folder = "Assets/AlienBugProjectFree_PixeliusVita",
        idle = "idle", walk = "walk_normal", height = 1.2f, bulk = 1.15f, damageBase = 4, damageGrowth = 1f, attackInterval = 2f };
    private static readonly Kind Demon = new Kind { prefab = "Assets/Demon Horror Creature with Weapon/Prefabs/Demon_default.prefab", folder = "Assets/Demon Horror Creature with Weapon",
        idle = "Demon|Idle1", walk = "Demon|Walk1", run = "Demon|Run1", attack = "Demon|Punch1", height = 3.1f, bulk = 1.1f, damageBase = 6, damageGrowth = 1f, attackInterval = 1f };
    private static readonly Kind Zombie = new Kind { prefab = "Assets/Zombie/Prefab/Zombie.prefab", folder = "Assets/Zombie",
        idle = "idle1", walk = "walk", run = "run", attack = "atack1", height = 2.4f, bulk = 1.25f, damageBase = 7, damageGrowth = 1.5f, attackInterval = 1.5f };
    private static readonly Kind Mutant = new Kind { prefab = "Assets/Mutant1/Prefab/Mutated1.prefab", folder = "Assets/Mutant1",
        height = 2.5f, bulk = 1.1f, pose = true, damageBase = 7, damageGrowth = 1.5f, attackInterval = 1.5f };
    private const int Level = 4;

    [MenuItem("Tools/Map4/Canavar Modellerini Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        Transform enemies = GameObject.Find("LevelBuilder/GeneratedMap/Enemies")?.transform;
        if (EditorApplication.isPlaying || scene.name != "Map_4" || enemies == null)
        {
            EditorUtility.DisplayDialog("Canavarlar", "Play modundan çık, Map_4'ü aç ve önce Final Harita Kur'u çalıştır.", "Tamam");
            return;
        }
        foreach (Kind k in new[] { Bug, Demon, Zombie, Mutant })
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(k.prefab) == null)
            {
                EditorUtility.DisplayDialog("Canavarlar", "Paket bulunamadı: " + k.prefab, "Tamam");
                return;
            }
            M4MaterialConverter.ConvertFolder(k.folder);
        }

        controllers.Clear();
        Undo.SetCurrentGroupName("Map4 Canavar Modelleri");
        int undoGroup = Undo.GetCurrentGroup();
        int tilki = 0;
        foreach (Transform enemy in enemies)
        {
            Kind kind = enemy.name.StartsWith("DikenBocegi") ? Bug
                      : enemy.name.StartsWith("GolgeYarasa") ? Demon
                      : enemy.name.StartsWith("OrmanTilkisi") ? (tilki++ % 2 == 0 ? Zombie : Mutant)
                      : null;
            if (kind != null) Dress(enemy, kind);
        }
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Map4 canavar modelleri kuruldu (böcek, demon, zombi, mutant). Ctrl+S ile kaydet.");
    }

    private static void Dress(Transform enemy, Kind kind)
    {
        // a. oyun nesnesi: ölçek 1, ayak zeminde, kutu görünüşü ve süzülme kapalı
        List<GameObject> oldModels = new List<GameObject>();
        foreach (Transform child in enemy)
        {
            string source = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject);
            if (child.name == "Model" || source == Bug.prefab || source == Demon.prefab || source == Zombie.prefab || source == Mutant.prefab)
                oldModels.Add(child.gameObject);
        }
        foreach (GameObject o in oldModels) Undo.DestroyObjectImmediate(o);
        Undo.RecordObject(enemy, "Canavar");
        enemy.localScale = Vector3.one;
        enemy.position = new Vector3(enemy.position.x, 0.05f, enemy.position.z);
        enemy.rotation = Quaternion.Euler(0f, FacingYaw(enemy.position), 0f);
        foreach (Renderer box in enemy.GetComponentsInChildren<Renderer>(true))   // eski kutu ve kanatlar
        {
            Undo.RecordObject(box, "Gizle");
            box.enabled = false;
        }
        M4Bobber bobber = enemy.GetComponent<M4Bobber>();
        if (bobber != null) { Undo.RecordObject(bobber, "Süzülme"); bobber.enabled = false; }   // yürüyen yaratık süzülmez

        // b. model: boyu ayarlanır, ayakları zemine oturur
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(kind.prefab), enemy);
        Undo.RegisterCreatedObjectUndo(model, "Model");
        model.name = "Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        Bounds b = LocalBounds(model.transform, enemy);
        float scale = kind.height / Mathf.Max(0.01f, b.size.y);
        model.transform.localScale = new Vector3(scale * kind.bulk, scale, scale * kind.bulk);
        b = LocalBounds(model.transform, enemy);
        model.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Undo.DestroyObjectImmediate(c);   // çarpışmayı kök yapar

        // c. çarpma alanı: modelin gövdesi kadar (tetikleyici)
        b = LocalBounds(model.transform, enemy);
        BoxCollider hit = enemy.GetComponent<BoxCollider>();
        if (hit != null)
        {
            Undo.RecordObject(hit, "Çarpma alanı");
            hit.center = b.center;
            hit.size = new Vector3(Mathf.Max(0.6f, b.size.x * 0.7f), b.size.y, Mathf.Max(0.6f, b.size.z * 0.7f));
            hit.isTrigger = true;
        }

        // d. animasyon: tek döngülü idle; animasyonu olmayana koddan duruş
        Animator animator = model.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = kind.idle != null ? BuildController(kind) : null;
        }
        if (kind.pose && model.GetComponent<M4CreaturePose>() == null) Undo.AddComponent<M4CreaturePose>(model);

        // e. beyin: gezinme, görme, takip, saldırı. Eski "değince sars" (M4Hazard) kapanır; sesini ve "-7" yazısını beyin devralır.
        M4Hazard hazard = enemy.GetComponent<M4Hazard>();
        M4MonsterAI ai = enemy.GetComponent<M4MonsterAI>();
        if (ai == null) ai = Undo.AddComponent<M4MonsterAI>(enemy.gameObject);
        SerializedObject so = new SerializedObject(ai);
        so.FindProperty("damage").intValue = Mathf.RoundToInt(kind.damageBase + (Level - 1) * kind.damageGrowth);
        so.FindProperty("attackInterval").floatValue = kind.attackInterval;
        so.FindProperty("attackRange").floatValue = Mathf.Max(1.6f, b.extents.z + 0.9f);   // iri yaratık uzaktan vurur
        so.FindProperty("eyeHeight").floatValue = Mathf.Min(kind.height * 0.85f, 2.6f);
        so.FindProperty("hitDelay").floatValue = Mathf.Min(0.45f, kind.attackInterval * 0.45f);
        if (hazard != null)
        {
            SerializedObject hs = new SerializedObject(hazard);
            so.FindProperty("hitSound").objectReferenceValue = hs.FindProperty("hitSound").objectReferenceValue;
            so.FindProperty("popupPrefab").objectReferenceValue = hs.FindProperty("popupPrefab").objectReferenceValue;
            Undo.RecordObject(hazard, "Eski tehlike");
            hazard.enabled = false;
        }
        so.ApplyModifiedProperties();
    }

    // Yaratık koridor boyunca baksın: açık komşu hücre yönü
    private static float FacingYaw(Vector3 pos)
    {
        int col = Mathf.RoundToInt(pos.x / M4FinalMapSetup.Cell), row = Mathf.RoundToInt(-pos.z / M4FinalMapSetup.Cell);
        string[] map = M4FinalMapSetup.Map;
        (int dr, int dc, float yaw)[] dirs = { (1, 0, 180f), (-1, 0, 0f), (0, 1, 90f), (0, -1, 270f) };
        foreach (var d in dirs)
        {
            string[] line = map[row + d.dr].Split(' ');
            if (line[col + d.dc] != "█") return d.yaw;
        }
        return 0f;
    }

    private static readonly Dictionary<Kind, RuntimeAnimatorController> controllers = new Dictionary<Kind, RuntimeAnimatorController>();

    // Her tür için tek controller: bu çalıştırmada ilk istenince taze üretilir, sonra aynısı verilir.
    //   Idle ⇄ Walk ⇄ Run "Speed" (m/s) ile; herhangi bir durumdan Attack "Attack" tetiğiyle, bitince Idle.
    private static RuntimeAnimatorController BuildController(Kind kind)
    {
        if (controllers.TryGetValue(kind, out RuntimeAnimatorController cached)) return cached;
        if (!AssetDatabase.IsValidFolder(Out)) AssetDatabase.CreateFolder("Assets/Map4ACM/CS_Tema", "Canavarlar");
        string name = System.IO.Path.GetFileNameWithoutExtension(kind.prefab);
        string path = Out + "/M4_" + name + ".controller";

        // önce döngüler: FBX yeniden import edilince eldeki klip nesneleri geçersizleşir, kliplerı sonra yükle
        foreach (string loop in new[] { kind.idle, kind.walk, kind.run })
            if (loop != null) { AnimationClip c = FindClip(kind.folder, loop); if (c != null) EnsureLoop(c); }
        AnimationClip idle = FindClip(kind.folder, kind.idle);
        AnimationClip walk = kind.walk != null ? FindClip(kind.folder, kind.walk) : null;
        AnimationClip run = kind.run != null ? FindClip(kind.folder, kind.run) : null;
        AnimationClip attack = kind.attack != null ? FindClip(kind.folder, kind.attack) : null;
        if (idle == null) return null;

        AssetDatabase.DeleteAsset(path);   // taze: yarım kalmış bir controller kalmasın
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState sIdle = sm.AddState("Idle");
        sIdle.motion = idle;
        sm.defaultState = sIdle;
        if (walk != null)
        {
            AnimatorState sWalk = sm.AddState("Walk");
            sWalk.motion = walk;
            AnimatorState sRun = sm.AddState("Run");
            sRun.motion = run != null ? run : walk;
            sRun.speed = run != null ? 1f : 2.2f;   // koşusu yoksa yürüme hızlı oynar
            Link(sIdle, sWalk, AnimatorConditionMode.Greater, 0.2f);
            Link(sWalk, sIdle, AnimatorConditionMode.Less, 0.2f);
            Link(sWalk, sRun, AnimatorConditionMode.Greater, 3f);
            Link(sRun, sWalk, AnimatorConditionMode.Less, 3f);
            Link(sIdle, sRun, AnimatorConditionMode.Greater, 3f);
        }
        if (attack != null)
        {
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            AnimatorState sAttack = sm.AddState("Attack");
            sAttack.motion = attack;
            sAttack.speed = Mathf.Max(1f, attack.length / (kind.attackInterval * 0.95f));   // iki vuruş arasına sığsın
            AnimatorStateTransition into = sm.AddAnyStateTransition(sAttack);
            into.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            into.duration = 0.1f;
            into.canTransitionToSelf = false;
            AnimatorStateTransition back = sAttack.AddTransition(sIdle);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = 0.15f;
        }
        AssetDatabase.SaveAssets();
        controllers[kind] = controller;
        return controller;
    }

    private static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.15f;
        t.AddCondition(mode, threshold, "Speed");
    }

    private static AnimationClip FindClip(string folder, string clipName)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }))
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                if (o is AnimationClip c && c.name == clipName) return c;
        return null;
    }

    // Idle sürekli dönsün: FBX içindeki klipte "Loop Time" açılır
    private static bool EnsureLoop(AnimationClip clip)
    {
        if (clip.isLooping) return false;
        string path = AssetDatabase.GetAssetPath(clip);
        if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) return false;
        ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
            if (clips[i].name == clip.name) clips[i].loopTime = true;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        return true;
    }

    private static Bounds LocalBounds(Transform t, Transform space)
    {
        Bounds result = new Bounds();
        bool first = true;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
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
}

// Eski "Standard" (Built-in) malzemeleri URP Lit'e çevirir; dokular, renk, normal ve parlaklık korunur.
public static class M4MaterialConverter
{
    public static int ConvertFolder(string folder)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m == null || !m.shader.name.StartsWith("Standard")) continue;

            // önce eski değerleri oku: shader değişince isimler farklılaşır
            bool doubleSided = m.shader.name.Contains("Double");
            Texture main = m.GetTexture("_MainTex"), bump = Tex(m, "_BumpMap"), metal = Tex(m, "_MetallicGlossMap");
            Texture occlusion = Tex(m, "_OcclusionMap"), emission = Tex(m, "_EmissionMap");
            Color color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            Color emissionColor = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            float smooth = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.5f;
            float glossScale = m.HasProperty("_GlossMapScale") ? m.GetFloat("_GlossMapScale") : 1f;
            float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float bumpScale = m.HasProperty("_BumpScale") ? m.GetFloat("_BumpScale") : 1f;
            float mode = m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 0f;
            float cutoff = m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : 0.5f;
            Vector2 tiling = m.GetTextureScale("_MainTex"), offset = m.GetTextureOffset("_MainTex");

            Undo.RecordObject(m, "URP'ye çevir");
            m.shader = lit;
            m.SetTexture("_BaseMap", main);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetTextureOffset("_BaseMap", offset);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", metal != null ? glossScale : smooth);
            Keyword(m, "_METALLICSPECGLOSSMAP", metal != null, "_MetallicGlossMap", metal);
            Keyword(m, "_NORMALMAP", bump != null, "_BumpMap", bump);
            m.SetFloat("_BumpScale", bumpScale);
            Keyword(m, "_OCCLUSIONMAP", occlusion != null, "_OcclusionMap", occlusion);
            bool emits = emission != null || emissionColor.maxColorComponent > 0.01f;
            Keyword(m, "_EMISSION", emits, "_EmissionMap", emission);
            m.SetColor("_EmissionColor", emissionColor);
            if (mode == 1f)   // Cutout: saç, yaprak vb.
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", cutoff);
                m.EnableKeyword("_ALPHATEST_ON");
            }
            if (doubleSided) m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            count++;
        }
        AssetDatabase.SaveAssets();
        return count;
    }

    private static Texture Tex(Material m, string name)
    {
        return m.HasProperty(name) ? m.GetTexture(name) : null;
    }

    private static void Keyword(Material m, string keyword, bool on, string texName, Texture tex)
    {
        if (tex != null) m.SetTexture(texName, tex);
        if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
    }
}
