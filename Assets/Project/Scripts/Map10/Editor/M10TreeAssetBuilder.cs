using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class M10TreeAssetBuilder
{
    private const string ModelFolder = "Assets/Project/Art/Models/Map10_Tree";
    private const string TexturesFolder = ModelFolder + "/textures";
    private const string MaterialsFolder = ModelFolder + "/Materials";
    private const string FbxPath = ModelFolder + "/tree_small_02_1k.fbx";

    private const string BarkDiffPath = TexturesFolder + "/tree_small_02_diff_1k.jpg";
    private const string BarkNormalPath = TexturesFolder + "/tree_small_02_nor_gl_1k.exr";

    private const string BranchDiffPath = TexturesFolder + "/tree_small_02_branch_diff_1k.png";
    private const string BranchNormalPath = TexturesFolder + "/tree_small_02_branch_nor_gl_1k.png";

    private const string LeavesDiffPath = TexturesFolder + "/tree_small_02_leaves_diff_1k.png";
    private const string LeavesAlphaPath = TexturesFolder + "/tree_small_02_leaves_alpha_1k.png";
    private const string LeavesNormalPath = TexturesFolder + "/tree_small_02_leaves_nor_gl_1k.png";
    private const string LeavesRgbaPath = TexturesFolder + "/tree_small_02_leaves_rgba_1k.png";

    private const string BarkMatPath = MaterialsFolder + "/M10_TreeBark.mat";
    private const string BranchMatPath = MaterialsFolder + "/M10_TreeBranch.mat";
    private const string LeavesMatPath = MaterialsFolder + "/M10_TreeLeaves.mat";
    private const string OptimizedMeshPath = ModelFolder + "/M10_TreeOptimizedMesh.asset";

    public const string TreePrefabPath = "Assets/Project/Art/Prefabs/Map10_Ygt/M10_MandarinTreeModel.prefab";

    static M10TreeAssetBuilder()
    {
        EditorApplication.delayCall += EnsureTreeAssetsOnLoad;
    }

    private static void EnsureTreeAssetsOnLoad()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            return;

        if (!File.Exists(FbxPath))
            return;

        bool needsRebuild =
            !File.Exists(LeavesRgbaPath) ||
            AssetDatabase.LoadAssetAtPath<Mesh>(OptimizedMeshPath) == null ||
            AssetDatabase.LoadAssetAtPath<Material>(BarkMatPath) == null ||
            AssetDatabase.LoadAssetAtPath<Material>(BranchMatPath) == null ||
            AssetDatabase.LoadAssetAtPath<Material>(LeavesMatPath) == null;

        GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TreePrefabPath);
        Mesh optMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OptimizedMeshPath);
        int optTris = 0;
        if (optMesh != null)
        {
            for (int s = 0; s < optMesh.subMeshCount; s++)
                optTris += (int)optMesh.GetIndexCount(s) / 3;
        }
        Transform sp = existingPrefab != null ? existingPrefab.transform.Find("ScalePivot") : null;
        if (sp == null || Mathf.Abs(sp.localPosition.x) > 0.01f || Mathf.Abs(sp.localPosition.z) > 0.01f || optTris < 35000)
        {
            needsRebuild = true;
        }

        if (needsRebuild)
        {
            BuildTreeAssets();
            return;
        }

        // Prefab hazır olsa bile açık sahnede 'Trees' üzerinde stray Map10Tree varsa veya CustomTreeModel eksik ağaç varsa temizle
        if (SceneManager.GetActiveScene().name == "Map_10")
        {
            EnsureWeaponWiredInScene();

            GameObject treesObj = GameObject.Find("Trees");
            bool hasStrayOnTrees = treesObj != null && (treesObj.GetComponent<Map10Tree>() != null || treesObj.transform.Find("Salinim") != null);
            bool hasUnconvertedTree = false;
            foreach (Map10Tree t in Object.FindObjectsByType<Map10Tree>(FindObjectsSortMode.None))
            {
                if (t != null && t.gameObject.name.ToLower() != "trees" && t.transform.Find("Salinim/TreeVisuals/CustomTreeModel") == null)
                {
                    hasUnconvertedTree = true;
                    break;
                }
            }
            if (hasStrayOnTrees || hasUnconvertedTree)
            {
                RefreshOpenSceneTrees(existingPrefab);
            }
        }
    }

    [MenuItem("Map10/Agac Modelini ve Materyallerini Hazirla")]
    public static void BuildTreeAssets()
    {
        if (!File.Exists(FbxPath))
        {
            Debug.LogWarning("[Map10] tree_small_02_1k.fbx bulunamadi: " + FbxPath);
            return;
        }

        EnsureFolder(MaterialsFolder);
        EnsureFolder("Assets/Project/Art/Prefabs/Map10_Ygt");

        if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        // 1. Normal haritalarini ve dal alfa ayarlarini duzelt
        ConfigureNormalTexture(BarkNormalPath);
        ConfigureNormalTexture(BranchNormalPath);
        ConfigureNormalTexture(LeavesNormalPath);
        ConfigureAlphaTexture(BranchDiffPath);

        // 2. Yaprak Diffuse + Alpha kanallarini tek RGBA dokuda birlestir (URP Alpha Clipping icin)
        BuildLeavesRgbaTexture();

        // 3. URP Materyallerini olustur/guncelle
        Material barkMat = CreateOrUpdateTreeMaterial(BarkMatPath, BarkDiffPath, BarkNormalPath, false, 0.12f);
        Material branchMat = CreateOrUpdateTreeMaterial(BranchMatPath, BranchDiffPath, BranchNormalPath, true, 0.15f);
        Material leavesMat = CreateOrUpdateTreeMaterial(LeavesMatPath, LeavesRgbaPath, LeavesNormalPath, true, 0.22f);

        // 4. FBX icinden uygun LOD'u secip normalize edilmis prefab olustur
        GameObject prefab = BuildNormalizedTreePrefab(barkMat, branchMat, leavesMat);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 5. Acik Map_10 sahnesindeki agaclari guncelle
        if (prefab != null)
        {
            RefreshOpenSceneTrees(prefab);
        }

        Debug.Log("[Map10] Tree Small 02 agac modeli, yaprak alfa dokusu ve URP materyalleri basariyla hazirlandi!");
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath)) return;

        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static void ConfigureNormalTexture(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        if (imp.textureType != TextureImporterType.NormalMap)
        {
            imp.textureType = TextureImporterType.NormalMap;
            imp.SaveAndReimport();
        }
    }

    private static void ConfigureAlphaTexture(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        if (!imp.alphaIsTransparency)
        {
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
    }

    private static void BuildLeavesRgbaTexture()
    {
        TextureImporter diffImp = AssetImporter.GetAtPath(LeavesDiffPath) as TextureImporter;
        TextureImporter alphaImp = AssetImporter.GetAtPath(LeavesAlphaPath) as TextureImporter;
        if (diffImp == null || alphaImp == null) return;

        bool prevDiffRead = diffImp.isReadable;
        bool prevAlphaRead = alphaImp.isReadable;

        if (!prevDiffRead)
        {
            diffImp.isReadable = true;
            diffImp.SaveAndReimport();
        }
        if (!prevAlphaRead)
        {
            alphaImp.isReadable = true;
            alphaImp.SaveAndReimport();
        }

        Texture2D diffTex = AssetDatabase.LoadAssetAtPath<Texture2D>(LeavesDiffPath);
        Texture2D alphaTex = AssetDatabase.LoadAssetAtPath<Texture2D>(LeavesAlphaPath);

        if (diffTex != null && alphaTex != null)
        {
            int w = diffTex.width;
            int h = diffTex.height;
            Color32[] diffPixels = diffTex.GetPixels32();
            Color32[] result = new Color32[diffPixels.Length];

            bool sameSize = (alphaTex.width == w && alphaTex.height == h);
            Color32[] alphaPixels = sameSize ? alphaTex.GetPixels32() : null;

            for (int i = 0; i < diffPixels.Length; i++)
            {
                Color32 d = diffPixels[i];
                byte aVal;
                if (sameSize)
                {
                    Color32 a = alphaPixels[i];
                    aVal = (byte)((a.r + a.g + a.b) / 3);
                }
                else
                {
                    int x = i % w;
                    int y = i / w;
                    Color ac = alphaTex.GetPixelBilinear((float)x / w, (float)y / h);
                    aVal = (byte)Mathf.RoundToInt(ac.grayscale * 255f);
                }
                result[i] = new Color32(d.r, d.g, d.b, aVal);
            }

            Texture2D combined = new Texture2D(w, h, TextureFormat.RGBA32, false);
            combined.SetPixels32(result);
            combined.Apply();
            File.WriteAllBytes(LeavesRgbaPath, combined.EncodeToPNG());
            Object.DestroyImmediate(combined);

            AssetDatabase.ImportAsset(LeavesRgbaPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter rgbaImp = AssetImporter.GetAtPath(LeavesRgbaPath) as TextureImporter;
            if (rgbaImp != null)
            {
                rgbaImp.alphaIsTransparency = true;
                rgbaImp.mipmapEnabled = true;
                rgbaImp.mipMapBias = -0.75f;
                rgbaImp.SaveAndReimport();
            }
        }

        if (!prevDiffRead)
        {
            diffImp.isReadable = false;
            diffImp.SaveAndReimport();
        }
        if (!prevAlphaRead)
        {
            alphaImp.isReadable = false;
            alphaImp.SaveAndReimport();
        }
    }

    private static Material CreateOrUpdateTreeMaterial(string matPath, string baseMapPath, string normalMapPath, bool alphaClip, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseMapPath);
        Texture2D normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalMapPath);

        if (baseTex != null)
        {
            mat.SetTexture("_BaseMap", baseTex);
            mat.mainTexture = baseTex;
        }
        if (normTex != null)
        {
            mat.SetTexture("_BumpMap", normTex);
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
        }

        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", 0f);

        if (alphaClip)
        {
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.24f);
            mat.SetFloat("_Cull", 0f); // Cift tarafli yaprak/dal gorunumu
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = 2450;
        }
        else
        {
            mat.SetFloat("_AlphaClip", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = 2000;
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject BuildNormalizedTreePrefab(Material barkMat, Material branchMat, Material leavesMat)
    {
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbxAsset == null)
        {
            Debug.LogWarning("[Map10] FBX yuklenemedi: " + FbxPath);
            return null;
        }

        GameObject root = new GameObject("M10_MandarinTreeModel");
        GameObject scalePivot = new GameObject("ScalePivot");
        scalePivot.transform.SetParent(root.transform);
        scalePivot.transform.localPosition = Vector3.zero;
        scalePivot.transform.localRotation = Quaternion.identity;
        scalePivot.transform.localScale = Vector3.one;

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "MeshRoot";

        // FBX'in kendi içe aktarılmış localRotation ve localScale eksen dönüşümünü KORU!
        Vector3 importedLocalRot = model.transform.localEulerAngles;
        Vector3 importedLocalScale = model.transform.localScale;
        model.transform.SetParent(scalePivot.transform, false);
        model.transform.localPosition = Vector3.zero;

        // Varsa gereksiz Collider/Animator/LODGroup kaldir ve hafif LOD sec
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        foreach (Animator a in model.GetComponentsInChildren<Animator>(true))
            Object.DestroyImmediate(a);
        foreach (LODGroup lg in model.GetComponentsInChildren<LODGroup>(true))
            Object.DestroyImmediate(lg);

        SelectOptimalLod(model);

        // Materyalleri adlandirmaya gore ata (bark / branch / leaves)
        MeshRenderer treeRend = model.GetComponentInChildren<MeshRenderer>(true);
        MeshFilter treeMf = model.GetComponentInChildren<MeshFilter>(true);
        if (treeRend != null)
        {
            Material[] mats = treeRend.sharedMaterials;
            string objName = treeRend.gameObject.name.ToLower();
            for (int i = 0; i < mats.Length; i++)
            {
                string mName = mats[i] != null ? mats[i].name.ToLower() : objName;
                if (mName.Contains("leaf") || mName.Contains("leaves") || objName.Contains("leaf") || objName.Contains("leaves"))
                {
                    mats[i] = leavesMat;
                }
                else if (mName.Contains("branch") || mName.Contains("twig") || objName.Contains("branch"))
                {
                    mats[i] = branchMat;
                }
                else
                {
                    mats[i] = barkMat;
                }
            }
            treeRend.sharedMaterials = mats;

            // Gövde+yaprak ağacında ağır gölge/probe geçişlerini kapat (FPS için çok büyük kazanç)
            treeRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            treeRend.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            treeRend.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            treeRend.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

            // Yüksek poligonlu (5M tris) FBX mesh'ini ~27K üçgenlik hafif oyun mesh'ine indirge ve kaydet
            if (treeMf != null && treeMf.sharedMesh != null)
            {
                Mesh optMesh = BuildOrLoadOptimizedMesh(treeMf.sharedMesh, mats);
                if (optMesh != null)
                {
                    treeMf.sharedMesh = optMesh;
                }
            }
        }

        // Eksen kontrolü: eğer ağacın gövde+tac yüksekliği Y yerine Z ekseninde yatıyorsa dik çevir
        Bounds bounds = CalculateHierarchyBounds(scalePivot);
        if (bounds.size.z > bounds.size.y * 1.15f)
        {
            scalePivot.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            bounds = CalculateHierarchyBounds(scalePivot);
        }

        // Eğer üst kısım alttan dar (ağaç baş aşağı ters) ise 180 derece düzelt
        if (IsTreeUpsideDown(scalePivot, bounds))
        {
            scalePivot.transform.localRotation = Quaternion.Euler(180f, 0f, 0f) * scalePivot.transform.localRotation;
            bounds = CalculateHierarchyBounds(scalePivot);
        }

        Debug.Log($"[Map10] Tree FBX rot={importedLocalRot}, scale={importedLocalScale}, boundsSize={bounds.size}");

        // Boyutu ~3.7m yukseklige normalize et ve tabanini Y=0 noktasina oturt
        if (bounds.size.y > 0.01f)
        {
            float targetHeight = 3.7f;
            float uniformScale = targetHeight / bounds.size.y;
            scalePivot.transform.localScale = Vector3.one * uniformScale;

            // Sadece Y tabanını Y=0'a oturt; X/Z'yi kaydırma ki gövde koridor merkezinden duvar içine kaymasın
            Bounds scaledBounds = CalculateHierarchyBounds(scalePivot);
            scalePivot.transform.localPosition += new Vector3(0f, -scaledBounds.min.y, 0f);
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, TreePrefabPath);
        Object.DestroyImmediate(root);
        return savedPrefab;
    }

    private struct BarkClusterKey : System.IEquatable<BarkClusterKey>
    {
        public int x, y, z, u, v;
        public bool Equals(BarkClusterKey o) => x == o.x && y == o.y && z == o.z && u == o.u && v == o.v;
        public override int GetHashCode()
        {
            unchecked
            {
                int h = x * 73856093;
                h = (h * 397) ^ (y * 19349663);
                h = (h * 397) ^ (z * 83492791);
                h = (h * 397) ^ (u * 131 + v);
                return h;
            }
        }
    }

    private static Mesh BuildOrLoadOptimizedMesh(Mesh sourceMesh, Material[] mats)
    {
        Mesh cachedOpt = AssetDatabase.LoadAssetAtPath<Mesh>(OptimizedMeshPath);
        if (cachedOpt != null && cachedOpt.subMeshCount == mats.Length)
        {
            int cachedTris = 0;
            for (int s = 0; s < cachedOpt.subMeshCount; s++)
                cachedTris += (int)cachedOpt.GetIndexCount(s) / 3;
            if (cachedTris >= 35000 && cachedTris <= 80000)
                return cachedOpt;
        }

        int totalSrcTris = 0;
        for (int s = 0; s < sourceMesh.subMeshCount; s++)
            totalSrcTris += (int)sourceMesh.GetIndexCount(s) / 3;

        if (totalSrcTris <= 45000) return sourceMesh;

        ModelImporter fbxImporter = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        bool wasReadable = fbxImporter != null && fbxImporter.isReadable;

        if (fbxImporter != null && !wasReadable)
        {
            fbxImporter.isReadable = true;
            fbxImporter.SaveAndReimport();
        }

        Mesh reloadedSrc = AssetDatabase.LoadAssetAtPath<Mesh>(FbxPath);
        if (reloadedSrc == null)
        {
            GameObject fbxGo = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            MeshFilter fbxMf = fbxGo != null ? fbxGo.GetComponentInChildren<MeshFilter>(true) : null;
            if (fbxMf != null) reloadedSrc = fbxMf.sharedMesh;
        }
        if (reloadedSrc == null) reloadedSrc = sourceMesh;

        Mesh opt = CreateDecimatedTreeMesh(reloadedSrc, mats);

        if (fbxImporter != null && !wasReadable)
        {
            fbxImporter.isReadable = false;
            fbxImporter.SaveAndReimport();
        }

        if (opt == null) return sourceMesh;

        if (AssetDatabase.LoadAssetAtPath<Mesh>(OptimizedMeshPath) != null)
        {
            AssetDatabase.DeleteAsset(OptimizedMeshPath);
        }
        AssetDatabase.CreateAsset(opt, OptimizedMeshPath);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<Mesh>(OptimizedMeshPath);
    }

    private static Mesh CreateDecimatedTreeMesh(Mesh src, Material[] mats)
    {
        if (src == null || !src.isReadable) return null;

        Vector3[] srcVerts = src.vertices;
        Vector3[] srcNorms = src.normals;
        Vector2[] srcUvs = src.uv;
        bool hasNorms = srcNorms != null && srcNorms.Length == srcVerts.Length;
        bool hasUvs = srcUvs != null && srcUvs.Length == srcVerts.Length;

        List<Vector3> outVerts = new List<Vector3>(36000);
        List<Vector3> outNorms = new List<Vector3>(36000);
        List<Vector2> outUvs = new List<Vector2>(36000);
        List<int[]> outSubTris = new List<int[]>(src.subMeshCount);

        for (int s = 0; s < src.subMeshCount; s++)
        {
            int[] subTris = src.GetTriangles(s);
            string mName = (s < mats.Length && mats[s] != null) ? mats[s].name.ToLower() : "";

            if (mName.Contains("leaf") || mName.Contains("leaves") || mName.Contains("branch"))
            {
                int targetTris = mName.Contains("branch") ? 10000 : 45000;
                outSubTris.Add(DecimateCardSubmesh(subTris, targetTris, srcVerts, srcNorms, srcUvs, hasNorms, hasUvs, outVerts, outNorms, outUvs));
            }
            else
            {
                outSubTris.Add(DecimateBarkSubmesh(subTris, src.bounds, 9000, srcVerts, srcNorms, srcUvs, hasNorms, hasUvs, outVerts, outNorms, outUvs));
            }
        }

        Mesh dst = new Mesh();
        dst.name = "M10_TreeOptimizedMesh";
        dst.indexFormat = outVerts.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;

        dst.SetVertices(outVerts);
        if (hasNorms) dst.SetNormals(outNorms);
        if (hasUvs) dst.SetUVs(0, outUvs);

        dst.subMeshCount = outSubTris.Count;
        int totalOutTris = 0;
        for (int s = 0; s < outSubTris.Count; s++)
        {
            dst.SetTriangles(outSubTris[s], s);
            totalOutTris += outSubTris[s].Length / 3;
        }

        if (!hasNorms) dst.RecalculateNormals();
        dst.RecalculateBounds();
        Debug.Log($"[Map10] Agac mesh optimize edildi: {srcVerts.Length} vert -> {outVerts.Count} vert, {totalOutTris} tris!");
        return dst;
    }

    private static int[] DecimateCardSubmesh(
        int[] subTris, int targetTris,
        Vector3[] srcVerts, Vector3[] srcNorms, Vector2[] srcUvs, bool hasNorms, bool hasUvs,
        List<Vector3> outVerts, List<Vector3> outNorms, List<Vector2> outUvs)
    {
        List<int> kept = new List<int>(Mathf.Min(subTris.Length, targetTris * 3));
        bool useQuads = false;
        if (subTris.Length >= 6 && (subTris.Length % 6 == 0))
        {
            int shared = 0;
            for (int a = 0; a < 3; a++)
                for (int b = 3; b < 6; b++)
                    if (subTris[a] == subTris[b]) shared++;
            useQuads = (shared >= 2);
        }
        int groupIndices = useQuads ? 6 : 3;
        int totalGroups = subTris.Length / groupIndices;
        int targetGroups = Mathf.Max(1, targetTris / (useQuads ? 2 : 1));
        int stride = Mathf.Max(1, totalGroups / targetGroups);
        float boost = stride > 2 ? Mathf.Clamp(1f + Mathf.Log(stride, 2f) * 0.22f, 1.25f, 2.25f) : 1f;

        Dictionary<int, int> localMap = new Dictionary<int, int>(6);

        for (int g = 0; g < totalGroups; g += stride)
        {
            int baseIdx = g * groupIndices;
            localMap.Clear();

            Vector3 center = Vector3.zero;
            int uniqueCount = 0;
            for (int k = 0; k < groupIndices; k++)
            {
                int sv = subTris[baseIdx + k];
                if (!localMap.ContainsKey(sv))
                {
                    localMap[sv] = -1;
                    center += srcVerts[sv];
                    uniqueCount++;
                }
            }
            if (uniqueCount > 0) center /= uniqueCount;

            for (int k = 0; k < groupIndices; k++)
            {
                int sv = subTris[baseIdx + k];
                if (!localMap.TryGetValue(sv, out int mapped) || mapped < 0)
                {
                    mapped = outVerts.Count;
                    localMap[sv] = mapped;
                    Vector3 p = srcVerts[sv];
                    if (boost > 1.01f) p = center + (p - center) * boost;
                    outVerts.Add(p);
                    if (hasNorms) outNorms.Add(srcNorms[sv]);
                    if (hasUvs) outUvs.Add(srcUvs[sv]);
                }
                kept.Add(mapped);
            }
        }

        return kept.ToArray();
    }

    private static int[] DecimateBarkSubmesh(
        int[] subTris, Bounds bounds, int targetMaxTris,
        Vector3[] srcVerts, Vector3[] srcNorms, Vector2[] srcUvs, bool hasNorms, bool hasUvs,
        List<Vector3> outVerts, List<Vector3> outNorms, List<Vector2> outUvs)
    {
        float cellSize = Mathf.Max(0.0001f, bounds.size.magnitude * 0.015f);
        List<int> kept = new List<int>();
        Dictionary<BarkClusterKey, int> clusterToOut = new Dictionary<BarkClusterKey, int>();

        for (int attempt = 0; attempt < 5; attempt++)
        {
            kept.Clear();
            clusterToOut.Clear();

            int startOutCount = outVerts.Count;
            List<Vector3> tmpPos = new List<Vector3>();
            List<Vector3> tmpNorm = new List<Vector3>();
            List<Vector2> tmpUv = new List<Vector2>();
            List<int> tmpCount = new List<int>();

            float invCell = 1f / cellSize;

            int GetOrAddCluster(int sv)
            {
                Vector3 p = srcVerts[sv];
                Vector2 uv = hasUvs ? srcUvs[sv] : Vector2.zero;
                BarkClusterKey key = new BarkClusterKey
                {
                    x = Mathf.RoundToInt(p.x * invCell),
                    y = Mathf.RoundToInt(p.y * invCell),
                    z = Mathf.RoundToInt(p.z * invCell),
                    u = Mathf.RoundToInt(uv.x * 8f),
                    v = Mathf.RoundToInt(uv.y * 8f)
                };

                if (!clusterToOut.TryGetValue(key, out int localIdx))
                {
                    localIdx = tmpPos.Count;
                    clusterToOut[key] = localIdx;
                    tmpPos.Add(p);
                    tmpNorm.Add(hasNorms ? srcNorms[sv] : Vector3.up);
                    tmpUv.Add(uv);
                    tmpCount.Add(1);
                }
                else
                {
                    tmpPos[localIdx] += p;
                    if (hasNorms) tmpNorm[localIdx] += srcNorms[sv];
                    tmpCount[localIdx]++;
                }
                return localIdx;
            }

            for (int i = 0; i + 2 < subTris.Length; i += 3)
            {
                int a = GetOrAddCluster(subTris[i]);
                int b = GetOrAddCluster(subTris[i + 1]);
                int c = GetOrAddCluster(subTris[i + 2]);
                if (a != b && b != c && a != c)
                {
                    kept.Add(startOutCount + a);
                    kept.Add(startOutCount + b);
                    kept.Add(startOutCount + c);
                }
            }

            if (kept.Count / 3 <= targetMaxTris || attempt == 4)
            {
                for (int i = 0; i < tmpPos.Count; i++)
                {
                    outVerts.Add(tmpPos[i] / tmpCount[i]);
                    if (hasNorms) outNorms.Add(tmpNorm[i].normalized);
                    if (hasUvs) outUvs.Add(tmpUv[i]);
                }
                break;
            }

            cellSize *= 1.4f;
        }

        return kept.ToArray();
    }

    private static bool IsTreeUpsideDown(GameObject scalePivot, Bounds bounds)
    {
        // Ağacın alt %25'i (gövde) ile üst %40'ının (taç) yatay genişliğini karşılaştır: taç alttan dar ise ağaç terstir
        MeshFilter[] filters = scalePivot.GetComponentsInChildren<MeshFilter>(true);
        if (filters.Length == 0) return false;

        float minY = bounds.min.y;
        float height = bounds.size.y;
        if (height < 0.01f) return false;

        float bottomMaxR2 = 0f;
        float topMaxR2 = 0f;
        int bottomCount = 0;
        int topCount = 0;

        foreach (MeshFilter mf in filters)
        {
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            Vector3[] verts = mf.sharedMesh.vertices;
            int step = Mathf.Max(1, verts.Length / 2000);
            for (int i = 0; i < verts.Length; i += step)
            {
                Vector3 wp = mf.transform.TransformPoint(verts[i]);
                float t = (wp.y - minY) / height;
                float r2 = (wp.x - bounds.center.x) * (wp.x - bounds.center.x) +
                           (wp.z - bounds.center.z) * (wp.z - bounds.center.z);
                if (t <= 0.25f)
                {
                    if (r2 > bottomMaxR2) bottomMaxR2 = r2;
                    bottomCount++;
                }
                else if (t >= 0.55f)
                {
                    if (r2 > topMaxR2) topMaxR2 = r2;
                    topCount++;
                }
            }
        }

        return bottomCount > 5 && topCount > 5 && bottomMaxR2 > topMaxR2 * 1.4f;
    }

    private static void SelectOptimalLod(GameObject model)
    {
        List<Transform> lodChildren = new List<Transform>();
        CollectLodTransforms(model.transform, lodChildren);

        if (lodChildren.Count <= 1) return;

        // Hedef: oyun icin akici poligon (LOD2 -> LOD1 -> LOD3 -> en dusuk uygun)
        Transform chosen = FindLodMatch(lodChildren, "lod2");
        if (chosen == null) chosen = FindLodMatch(lodChildren, "lod1");
        if (chosen == null) chosen = FindLodMatch(lodChildren, "lod3");

        if (chosen == null)
        {
            int bestTris = int.MaxValue;
            foreach (Transform t in lodChildren)
            {
                int tris = CountTriangles(t.gameObject);
                if (tris >= 1500 && tris < bestTris)
                {
                    bestTris = tris;
                    chosen = t;
                }
            }
        }
        if (chosen == null) chosen = lodChildren[lodChildren.Count - 1];

        foreach (Transform t in lodChildren)
        {
            if (t != null && t != chosen && !chosen.IsChildOf(t))
            {
                Object.DestroyImmediate(t.gameObject);
            }
        }

        Debug.Log($"[Map10] Agac LOD secildi: {chosen.name} ({CountTriangles(chosen.gameObject)} tris)");
    }

    private static void CollectLodTransforms(Transform parent, List<Transform> list)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c.name.ToLower().Contains("lod"))
            {
                list.Add(c);
            }
            else
            {
                CollectLodTransforms(c, list);
            }
        }
    }

    private static Transform FindLodMatch(List<Transform> list, string token)
    {
        foreach (Transform t in list)
        {
            if (t.name.ToLower().Contains(token))
            {
                int tris = CountTriangles(t.gameObject);
                if (tris > 0) return t;
            }
        }
        return null;
    }

    private static int CountTriangles(GameObject obj)
    {
        int total = 0;
        foreach (MeshFilter mf in obj.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh != null) total += mf.sharedMesh.triangles.Length / 3;
        }
        return total;
    }

    private static Bounds CalculateHierarchyBounds(GameObject obj)
    {
        MeshFilter[] filters = obj.GetComponentsInChildren<MeshFilter>(true);
        bool hasBounds = false;
        Bounds total = new Bounds();

        foreach (MeshFilter mf in filters)
        {
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Vector3 c = mb.center;
            Vector3 e = mb.extents;

            for (int ix = -1; ix <= 1; ix += 2)
            for (int iy = -1; iy <= 1; iy += 2)
            for (int iz = -1; iz <= 1; iz += 2)
            {
                Vector3 localPt = c + new Vector3(e.x * ix, e.y * iy, e.z * iz);
                Vector3 worldPt = mf.transform.TransformPoint(localPt);
                if (!hasBounds)
                {
                    total = new Bounds(worldPt, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    total.Encapsulate(worldPt);
                }
            }
        }

        if (!hasBounds) return new Bounds(obj.transform.position, Vector3.one);
        return total;
    }

    private static void RefreshOpenSceneTrees(GameObject prefab)
    {
        if (SceneManager.GetActiveScene().name != "Map_10") return;

        Map10TreeManager mgr = Object.FindFirstObjectByType<Map10TreeManager>();
        if (mgr != null)
        {
            mgr.SetTreeModelPrefab(prefab);
            EditorUtility.SetDirty(mgr);
        }

        // 'Trees' konteyner objesinin üzerinde yanlışlıkla kalmış Map10Tree ve Salinim varsa temizle
        GameObject treesContainer = GameObject.Find("Trees");
        if (treesContainer != null)
        {
            Map10Tree strayOnContainer = treesContainer.GetComponent<Map10Tree>();
            if (strayOnContainer != null) Object.DestroyImmediate(strayOnContainer);

            Transform straySalinim = treesContainer.transform.Find("Salinim");
            if (straySalinim != null) Object.DestroyImmediate(straySalinim.gameObject);

            Transform strayVisuals = treesContainer.transform.Find("TreeVisuals");
            if (strayVisuals != null) Object.DestroyImmediate(strayVisuals.gameObject);

            EditorUtility.SetDirty(treesContainer);
        }

        // Tüm harita ağaçlarına (Limon / Portakal / Mandalina) eksikse Map10Tree ekle ve yenile
        Map10TreeManager.AttachTrees();

        foreach (Map10Tree tree in Object.FindObjectsByType<Map10Tree>(FindObjectsSortMode.None))
        {
            if (tree != null)
            {
                tree.SetTreeModelPrefab(prefab, true);
                EditorUtility.SetDirty(tree);
            }
        }

        // Yanlışlıkla Path_Exit veya ExitPortalVisuals'a eklenmiş Map10Finish varsa temizle ve Exit'i en sondaki yerine oturt
        Transform pathExitTr = null;
        GameObject pathExitObj = GameObject.Find("Path_Exit_39_19");
        if (pathExitObj != null) pathExitTr = pathExitObj.transform;

        foreach (Map10Finish fin in Object.FindObjectsByType<Map10Finish>(FindObjectsSortMode.None))
        {
            if (fin == null) continue;
            string n = fin.gameObject.name.ToLower();
            if (n.StartsWith("path_") || n == "exitportalvisuals")
            {
                Object.DestroyImmediate(fin);
                continue;
            }

            if (pathExitTr != null && n.StartsWith("exit"))
            {
                Vector3 targetPos = new Vector3(pathExitTr.position.x, 0.5f, pathExitTr.position.z);
                if (Vector3.Distance(fin.transform.position, targetPos) > 0.5f)
                {
                    fin.transform.position = targetPos;
                    EditorUtility.SetDirty(fin.transform);
                }
            }
        }

        EnsureWeaponWiredInScene();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private static void EnsureWeaponWiredInScene()
    {
        GameObject weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Awbmecreations/Free Low Poly Weapons/Prefabs/Weapon_3 New.prefab"
        );
        if (weaponPrefab == null) return;

        foreach (Map10CameraFollow camFollow in Object.FindObjectsByType<Map10CameraFollow>(FindObjectsSortMode.None))
        {
            if (camFollow != null && camFollow.GetComponent<Camera>() != null)
            {
                camFollow.SetCustomWeaponPrefab(weaponPrefab);
                EditorUtility.SetDirty(camFollow);
            }
        }
    }
}
