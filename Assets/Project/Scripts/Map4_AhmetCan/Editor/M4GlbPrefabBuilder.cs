using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// AI NOTU: Projede glTF içe aktarıcı yok. .glb modeller bir Python dönüştürücüyle <ad>.obj (her glTF mesh'i "g mN" grubu,
//          kendi düğüm uzayında) + <ad>.json (hiyerarşi, TRS, malzeme) + Dokular/ klasörüne çevrilir; bu sınıf onlardan
//          URP Lit malzemeli prefab kurar. Map4'e özel; kullananlar: M4BazookaModelSetup (bazuka), M4VortexSetup (girdap).
/// <summary>
/// OBJ + JSON'dan glTF hiyerarşisini aynen kuran prefab yapıcı. Düğüm adları korunur (ör. Muzzle_Transform).
/// Malzemeler: temel renk/doku (+döşeme), metal/pürüzsüzlük haritası, ışıma (emission), şeffaflık, çift yüz.
/// Tekrar çalıştırılabilir: var olan malzemeleri günceller, prefab'ın üstüne yazar.
/// </summary>
public static class M4GlbPrefabBuilder
{
    [System.Serializable] private class Node { public string name; public int parent; public float[] pos, rot, scale; public int mesh, material; }
    [System.Serializable] private class Mat { public string name; public int index; public float[] color, tiling, emission; public float metallic, smoothness; public bool transparent, doubleSided; public string baseMap, metalMap, emissionMap; }
    [System.Serializable] private class Data { public Node[] nodes; public Mat[] materials; }

    // dir: "Assets/.../" (sonunda /), name: dosya adı (uzantısız), prefix: malzeme adı öneki (PB_00_...)
    public static GameObject Build(string dir, string name, string prefabPath, string prefix, string rootName)
    {
        Data data = JsonUtility.FromJson<Data>(File.ReadAllText(dir + name + ".json"));

        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(dir + name + ".obj");
        if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();
        }
        Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(dir + name + ".obj"))
            if (o is Mesh m) meshes[m.name] = m;

        Folder(dir + "Malzemeler/");
        Material[] materials = new Material[data.materials.Length];
        for (int i = 0; i < data.materials.Length; i++) materials[i] = MakeMaterial(dir, prefix, data.materials[i]);

        Transform[] built = new Transform[data.nodes.Length];
        for (int i = 0; i < data.nodes.Length; i++)
        {
            Node n = data.nodes[i];
            Transform t = new GameObject(n.name).transform;
            built[i] = t;
            if (n.parent >= 0) t.SetParent(built[n.parent], false);
            t.localPosition = new Vector3(n.pos[0], n.pos[1], n.pos[2]);
            t.localRotation = new Quaternion(n.rot[0], n.rot[1], n.rot[2], n.rot[3]);
            t.localScale = new Vector3(n.scale[0], n.scale[1], n.scale[2]);
            if (n.mesh < 0) continue;
            if (!meshes.TryGetValue("m" + n.mesh, out Mesh mesh))
            {
                Debug.LogError("[" + name + "] OBJ'de m" + n.mesh + " parçası yok.");
                continue;
            }
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = materials[n.material];
            r.shadowCastingMode = data.materials[n.material].transparent ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        GameObject root = built[0].gameObject;
        root.name = rootName;
        Directory.CreateDirectory(Path.GetDirectoryName(prefabPath));
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        Debug.Log("[" + rootName + "] Prefab hazır: " + prefabPath);
        return prefab;
    }

    private static Material MakeMaterial(string dir, string prefix, Mat m)
    {
        string path = dir + "Malzemeler/" + prefix + "_" + m.index.ToString("00") + "_" + m.name.Replace("MAT_", "") + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        Color c = new Color(m.color[0], m.color[1], m.color[2], m.color[3]).gamma;   // glTF renkleri doğrusal
        mat.SetColor("_BaseColor", c);
        Vector2 tiling = m.tiling != null && m.tiling.Length == 2 ? new Vector2(m.tiling[0], m.tiling[1]) : Vector2.one;
        if (!string.IsNullOrEmpty(m.baseMap))
        {
            mat.SetTexture("_BaseMap", Texture(dir + "Dokular/" + m.baseMap, true));
            mat.SetTextureScale("_BaseMap", tiling);
        }
        if (!string.IsNullOrEmpty(m.metalMap))
        {
            mat.SetTexture("_MetallicGlossMap", Texture(dir + "Dokular/" + m.metalMap, false));
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 1f);
        }
        else
        {
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", m.smoothness);
        }
        mat.SetFloat("_Metallic", m.metallic);
        mat.SetFloat("_Cull", m.doubleSided || m.transparent ? 0f : 2f);

        // ışıma (kor, rün): HDR renk, varsa ışıma dokusuyla çarpılır
        bool glows = m.emission != null && m.emission.Length == 3 && (m.emission[0] + m.emission[1] + m.emission[2]) > 0.001f;
        if (glows)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(m.emission[0], m.emission[1], m.emission[2]));
            mat.SetTexture("_EmissionMap", string.IsNullOrEmpty(m.emissionMap) ? null : Texture(dir + "Dokular/" + m.emissionMap, true));
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else mat.DisableKeyword("_EMISSION");

        // şeffaf parçalar: alfa karışımlı
        mat.SetFloat("_Surface", m.transparent ? 1f : 0f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", m.transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
        mat.SetFloat("_DstBlend", m.transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
        mat.SetFloat("_ZWrite", m.transparent ? 0f : 1f);
        if (m.transparent) mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = m.transparent ? (int)RenderQueue.Transparent : -1;
        mat.SetOverrideTag("RenderType", m.transparent ? "Transparent" : "Opaque");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D Texture(string path, bool srgb)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.sRGBTexture != srgb)
        {
            importer.sRGBTexture = srgb;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void Folder(string path)
    {
        string p = path.TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(p)) AssetDatabase.CreateFolder(Path.GetDirectoryName(p), Path.GetFileName(p));
    }
}
