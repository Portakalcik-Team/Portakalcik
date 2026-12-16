using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// AI NOTU: Map4'e özel (ortak değil). Ağaç modeli Assets/Map4ACM/Modeller/PortakalAgaci.
/// <summary>
/// Map4'ün portakal ağacı modeli (Map4ACM/Modeller/PortakalAgaci, AI ile üretilmiş portakal-agaci.glb'den).
/// 1) Prefab'ı kurar: gövde, yapraklar, çiçekler + "Portakallar" altında her portakal kendi merkezinde döner/düşer.
/// 2) Açık sahnedeki her M4OrangeTree'ye modeli giydirir (eski kutu görünümü gizlenir, collider ve verim aynen kalır).
/// İkisi de tekrar çalıştırılabilir.
/// </summary>
public static class M4OrangeTreeSetup
{
    private const string ModelDir = "Assets/Map4ACM/Modeller/PortakalAgaci/";
    private const string ModelPath = ModelDir + "PortakalAgaci.obj";
    private const string MaterialDir = ModelDir + "Malzemeler/";
    private const string PrefabPath = "Assets/Map4ACM/Prefablar/M4_PortakalAgaci.prefab";
    private const float FruitGlow = 0.7f;    // portakal ışıması (0 = yok)
    private const float ModelScale = 0.8f;   // taç ~2.9 m genişlik, ~2.6 m boy: 3.12 m'lik hücreye sığar

    [MenuItem("Tools/Map4/Portakal Ağacı Prefab'ını Kur")]
    public static void BuildPrefab()
    {
        ConfigureImport();
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(model);
        PrefabUtility.UnpackPrefabInstance(tree, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        tree.name = "PortakalAgaci";

        // her portakalı merkezindeki bir pivotun altına al: düşerken kendi etrafında döner, küçülürken yerinde küçülür
        Transform fruits = new GameObject("Portakallar").transform;
        fruits.SetParent(tree.transform, false);
        List<Transform> list = new List<Transform>();
        foreach (Transform child in tree.transform)
            if (child.name.StartsWith("Portakal_")) list.Add(child);
        foreach (Transform mesh in list)
        {
            Transform pivot = new GameObject(mesh.name).transform;
            pivot.SetParent(fruits, false);
            pivot.localPosition = mesh.GetComponent<Renderer>().bounds.center;
            mesh.name = "Mesh";
            mesh.SetParent(pivot, true);
        }
        foreach (Renderer r in tree.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = r.name == "Cicekler" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            r.receiveShadows = true;
        }

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
        PrefabUtility.SaveAsPrefabAsset(tree, PrefabPath);
        Object.DestroyImmediate(tree);
        Debug.Log("[Portakal Ağacı] Prefab hazır: " + PrefabPath + " (" + list.Count + " portakal)");
    }

    [MenuItem("Tools/Map4/Sahnedeki Ağaçlara Modeli Giydir")]
    public static void DressScene()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            BuildPrefab();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        int count = 0;
        foreach (M4OrangeTree tree in Object.FindObjectsByType<M4OrangeTree>(FindObjectsInactive.Include))
        {
            Transform root = tree.transform;
            Undo.RegisterFullObjectHierarchyUndo(root.gameObject, "Ağaç modeli");

            // zemin: eski görünümün (veya collider'ın) alt kenarı
            Bounds bounds = new Bounds(root.position, Vector3.zero);
            Collider col = root.GetComponent<Collider>();
            Renderer own = root.GetComponent<Renderer>();
            if (own != null) bounds = own.bounds;
            else if (col != null) bounds = col.bounds;
            float ground = bounds.min.y;

            Transform old = root.Find("Model");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            if (own != null) own.enabled = false;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            model.name = "Model";
            Transform m = model.transform;
            // kök ölçeği tekdüze olmayabilir (ör. 1.5 × 2.5 × 1.5 kutu): model dünyada yine ModelScale boyunda olsun
            Vector3 lossy = root.lossyScale;
            m.localScale = new Vector3(ModelScale / lossy.x, ModelScale / lossy.y, ModelScale / lossy.z);
            m.localRotation = Quaternion.identity;
            m.position = new Vector3(root.position.x, ground, root.position.z);

            SerializedObject so = new SerializedObject(tree);
            so.FindProperty("model").objectReferenceValue = m;
            SerializedProperty fruits = so.FindProperty("fruits");
            Transform group = m.Find("Portakallar");
            fruits.arraySize = group.childCount;
            for (int i = 0; i < group.childCount; i++) fruits.GetArrayElementAtIndex(i).objectReferenceValue = group.GetChild(i);
            so.ApplyModifiedProperties();
            count++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Portakal Ağacı] " + count + " ağaca model giydirildi.");
    }

    // OBJ'nin malzeme yuvaları (Kabuk, Yaprak, Portakal, Sap, Cicek) URP Lit malzemelere bağlanır.
    private static void ConfigureImport()
    {
        Directory(MaterialDir);
        Dictionary<string, Material> materials = new Dictionary<string, Material>
        {
            { "Kabuk", Lit("Kabuk", 1.1f, false, 0f) },
            { "Yaprak", Lit("Yaprak", 0.62f, true, 0.45f) },
            { "Portakal", Lit("Portakal", 1.32f, false, 0f) },
            { "Sap", Lit("Sap", 1.35f, true, 0f) },
            { "Cicek", Lit(null, 0f, true, 0f) },
        };

        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.isReadable = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        foreach (var pair in materials)
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
        importer.SaveAndReimport();
    }

    private static Material Lit(string texture, float normalScale, bool doubleSided, float alphaCutoff)
    {
        string name = texture ?? "Cicek";
        string path = MaterialDir + "PA_" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }

        if (texture != null)
        {
            string tex = ModelDir + "Dokular/" + texture;
            mat.SetTexture("_BaseMap", Texture(tex + "_renk.png", TextureImporterType.Default, true));
            mat.SetTexture("_BumpMap", Texture(tex + "_normal.png", TextureImporterType.NormalMap, false));
            mat.SetFloat("_BumpScale", normalScale);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", Texture(tex + "_metal.png", TextureImporterType.Default, false));
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 1f);   // metal dokusunun alfası (1 − pürüzlülük) ile çarpılır
            mat.SetColor("_BaseColor", Color.white);
        }
        else
        {
            mat.SetColor("_BaseColor", new Color(0.965f, 0.93f, 0.839f));   // çiçek: dokusuz krem beyazı
            mat.SetFloat("_Smoothness", 0.38f);
        }

        // portakal kendi rengiyle hafifçe parlar: gece sisinde ağaçta seçilsin (emisyon sisle yine söner)
        if (texture == "Portakal")
        {
            mat.SetTexture("_EmissionMap", mat.GetTexture("_BaseMap"));
            mat.SetColor("_EmissionColor", Color.white * FruitGlow);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
        mat.SetFloat("_AlphaClip", alphaCutoff > 0f ? 1f : 0f);
        mat.SetFloat("_Cutoff", alphaCutoff);
        if (alphaCutoff > 0f) mat.EnableKeyword("_ALPHATEST_ON");
        else mat.DisableKeyword("_ALPHATEST_ON");
        mat.renderQueue = alphaCutoff > 0f ? (int)RenderQueue.AlphaTest : -1;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D Texture(string path, TextureImporterType type, bool srgb)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != type || importer.sRGBTexture != srgb)
        {
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void Directory(string path)
    {
        if (!AssetDatabase.IsValidFolder(path.TrimEnd('/')))
            AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(path.TrimEnd('/')), System.IO.Path.GetFileName(path.TrimEnd('/')));
    }
}
