using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class M10MonsterAssetBuilder
{
    private const string ModelFolder = "Assets/Project/Art/Models/Map10_Monster";
    private const string TexturesFolder = ModelFolder + "/Textures";
    private const string MaterialsFolder = ModelFolder + "/Materials";
    private const string FbxPath = ModelFolder + "/SK_Mesh.fbx";

    private const string BodyBasePath = TexturesFolder + "/T_Demon_skin_2/T_Demon_skin_2_BaseColor.png";
    private const string BodyNormalPath = TexturesFolder + "/T_Demon_skin_2/T_Demon_skin_2_Normal.png";
    private const string BodyEmissivePath = TexturesFolder + "/T_Demon_skin_2/T_Demon_skin_2_Emissive.png";

    private const string MaceBasePath = TexturesFolder + "/T_Mace_skin_2/T_Mace_skin_2_BaseColor.png";
    private const string MaceNormalPath = TexturesFolder + "/T_Mace_skin_2/T_Mace_skin_2_Normal.png";

    private const string MouthBasePath = TexturesFolder + "/T_mouth/T_Paint_mouth_BaseColor.png";
    private const string MouthNormalPath = TexturesFolder + "/T_mouth/T_Paint_mouth_Normal.png";

    private const string EyeBasePath = TexturesFolder + "/T_yellow_Eye/T_yellow_eye_albedo.tga";
    private const string EyeNormalPath = TexturesFolder + "/T_yellow_Eye/T_yellow_eye_normal.tga";
    private const string EyeEmissivePath = TexturesFolder + "/T_yellow_Eye/T_yellow_eye_emissive.tga";

    private const string BodyMatPath = MaterialsFolder + "/M10_DemonBody.mat";
    private const string MaceMatPath = MaterialsFolder + "/M10_DemonMace.mat";
    private const string MouthMatPath = MaterialsFolder + "/M10_DemonMouth.mat";
    private const string EyeMatPath = MaterialsFolder + "/M10_DemonEye.mat";
    private const string CorneaMatPath = MaterialsFolder + "/M10_DemonCornea.mat";
    private const string ControllerPath = "Assets/Project/Art/M10_Anim/M10_Monster.controller";

    public const string MonsterPrefabPath = "Assets/Project/Art/Prefabs/Map10_Ygt/M10_MonsterModel.prefab";

    static M10MonsterAssetBuilder()
    {
        EditorApplication.delayCall += EnsureMonsterAssetsOnLoad;
    }

    private static void EnsureMonsterAssetsOnLoad()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            return;

        if (!File.Exists(FbxPath))
            return;

        GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterPrefabPath);
        Transform sp = existingPrefab != null ? existingPrefab.transform.Find("ScalePivot") : null;
        bool hasStrayCamera = existingPrefab != null && existingPrefab.GetComponentInChildren<Camera>(true) != null;

        bool needsBuild =
            AssetDatabase.LoadAssetAtPath<Material>(BodyMatPath) == null ||
            AssetDatabase.LoadAssetAtPath<Material>(MaceMatPath) == null ||
            AssetDatabase.LoadAssetAtPath<Material>(MouthMatPath) == null ||
            AssetDatabase.LoadAssetAtPath<Material>(EyeMatPath) == null ||
            existingPrefab == null ||
            hasStrayCamera ||
            sp == null ||
            sp.localScale.y < 0.58f;

        if (needsBuild)
        {
            BuildMonsterAssets();
            return;
        }

        if (SceneManager.GetActiveScene().name == "Map_10")
        {
            bool anyMissing = false;
            foreach (Map10Enemy e in Object.FindObjectsByType<Map10Enemy>(FindObjectsSortMode.None))
            {
                if (e != null && e.transform.Find("EnemyVisuals/CustomMonsterModel") == null)
                {
                    anyMissing = true;
                    break;
                }
            }
            if (anyMissing && existingPrefab != null)
            {
                RefreshOpenSceneEnemies(existingPrefab);
            }
        }
    }

    [MenuItem("Map10/Canavar Modelini ve Materyallerini Hazirla")]
    public static void BuildMonsterAssets()
    {
        if (!File.Exists(FbxPath))
        {
            Debug.LogWarning("[Map10] Canavar FBX bulunamadi: " + FbxPath);
            return;
        }

        EnsureFolder(MaterialsFolder);
        EnsureFolder("Assets/Project/Art/Prefabs/Map10_Ygt");

        ConfigureMonsterFbxImporter();

        if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        // 1. Dokuları performanslı boyuta (1024/512) indirip normal map ayarlarını yap
        ConfigureTexture(BodyBasePath, false, 1024);
        ConfigureTexture(BodyNormalPath, true, 1024);
        ConfigureTexture(BodyEmissivePath, false, 1024);

        ConfigureTexture(MaceBasePath, false, 1024);
        ConfigureTexture(MaceNormalPath, true, 1024);

        ConfigureTexture(MouthBasePath, false, 512);
        ConfigureTexture(MouthNormalPath, true, 512);

        ConfigureTexture(EyeBasePath, false, 512);
        ConfigureTexture(EyeNormalPath, true, 512);
        ConfigureTexture(EyeEmissivePath, false, 512);

        // 2. URP Canavar Materyallerini oluştur
        Material bodyMat = CreateOrUpdateMat(BodyMatPath, BodyBasePath, BodyNormalPath, BodyEmissivePath,
            new Color(1.4f, 0.45f, 0.12f), 0f, 0.35f, false);
        Material maceMat = CreateOrUpdateMat(MaceMatPath, MaceBasePath, MaceNormalPath, null,
            Color.black, 0.65f, 0.45f, false);
        Material mouthMat = CreateOrUpdateMat(MouthMatPath, MouthBasePath, MouthNormalPath, null,
            Color.black, 0f, 0.3f, false);
        Material eyeMat = CreateOrUpdateMat(EyeMatPath, EyeBasePath, EyeNormalPath, EyeEmissivePath,
            new Color(1.6f, 0.85f, 0.1f), 0f, 0.75f, false);
        Material corneaMat = CreateOrUpdateMat(CorneaMatPath, null, null, null,
            Color.black, 0f, 0.92f, true);

        // 3. FBX içindeki animasyon klibi varsa AnimatorController kur
        RuntimeAnimatorController animCtrl = BuildMonsterControllerIfClipValid();

        // 4. Minyon ama belirgin boyda (~1.28m) ve +Z öne bakan canavar prefabını oluştur
        GameObject prefab = BuildNormalizedMonsterPrefab(bodyMat, maceMat, mouthMat, eyeMat, corneaMat, animCtrl);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        if (prefab != null)
        {
            RefreshOpenSceneEnemies(prefab);
        }

        Debug.Log("[Map10] Canavar modeli optimize edildi (~1.28m, kamera/ışık temiz, GPU instancing)!");
    }

    private static void ConfigureMonsterFbxImporter()
    {
        ModelImporter imp = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (imp == null) return;

        bool changed = false;
        if (imp.importCameras)
        {
            imp.importCameras = false;
            changed = true;
        }
        if (imp.importLights)
        {
            imp.importLights = false;
            changed = true;
        }
        if (imp.meshCompression != ModelImporterMeshCompression.Medium)
        {
            imp.meshCompression = ModelImporterMeshCompression.Medium;
            changed = true;
        }
        if (changed)
        {
            imp.SaveAndReimport();
        }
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
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void ConfigureTexture(string path, bool isNormal, int maxSize)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;

        bool changed = false;
        TextureImporterType targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (imp.textureType != targetType)
        {
            imp.textureType = targetType;
            changed = true;
        }
        if (imp.maxTextureSize != maxSize)
        {
            imp.maxTextureSize = maxSize;
            changed = true;
        }
        if (changed) imp.SaveAndReimport();
    }

    private static Material CreateOrUpdateMat(
        string matPath, string basePath, string normalPath, string emissivePath,
        Color emissionColor, float metallic, float smoothness, bool transparentGlass)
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

        if (transparentGlass)
        {
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.14f));
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        Texture2D baseTex = !string.IsNullOrEmpty(basePath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(basePath) : null;
        Texture2D normTex = !string.IsNullOrEmpty(normalPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;
        Texture2D emisTex = !string.IsNullOrEmpty(emissivePath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(emissivePath) : null;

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
        if (emisTex != null)
        {
            mat.SetTexture("_EmissionMap", emisTex);
            mat.SetColor("_EmissionColor", emissionColor);
            mat.EnableKeyword("_EMISSION");
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
        }

        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.enableInstancing = true;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static RuntimeAnimatorController BuildMonsterControllerIfClipValid()
    {
        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(FbxPath);
        AnimationClip bestClip = null;
        foreach (Object o in subAssets)
        {
            AnimationClip clip = o as AnimationClip;
            if (clip != null && !clip.name.StartsWith("__preview__") && clip.length > 0.15f)
            {
                if (AnimationUtility.GetCurveBindings(clip).Length > 0)
                {
                    bestClip = clip;
                    break;
                }
            }
        }

        if (bestClip == null) return null;

        EnsureFolder("Assets/Project/Art/M10_Anim");
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorState state = ctrl.layers[0].stateMachine.AddState("MonsterMotion");
        state.motion = bestClip;
        ctrl.layers[0].stateMachine.defaultState = state;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
    }

    private static GameObject BuildNormalizedMonsterPrefab(
        Material bodyMat, Material maceMat, Material mouthMat, Material eyeMat, Material corneaMat, RuntimeAnimatorController animCtrl)
    {
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbxAsset == null) return null;

        GameObject root = new GameObject("M10_MonsterModel");
        GameObject scalePivot = new GameObject("ScalePivot");
        scalePivot.transform.SetParent(root.transform);
        scalePivot.transform.localPosition = Vector3.zero;
        scalePivot.transform.localRotation = Quaternion.identity;
        scalePivot.transform.localScale = Vector3.one;

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "MeshRoot";
        model.transform.SetParent(scalePivot.transform, false);
        model.transform.localPosition = Vector3.zero;

        foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        foreach (AudioListener al in model.GetComponentsInChildren<AudioListener>(true))
            Object.DestroyImmediate(al);
        StripCamerasAndLights(model);

        Animator anim = model.GetComponent<Animator>();
        if (animCtrl != null)
        {
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = animCtrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullCompletely;
        }
        else if (anim != null)
        {
            Object.DestroyImmediate(anim);
        }

        // Materyalleri parça adına göre ata
        Renderer eyeRefRend = null;
        Renderer bodyRefRend = null;

        foreach (Renderer rend in model.GetComponentsInChildren<Renderer>(true))
        {
            string n = rend.gameObject.name.ToLower();
            Material targetMat = bodyMat;
            if (n.Contains("mace"))
            {
                targetMat = maceMat;
            }
            else if (n.Contains("mouth"))
            {
                targetMat = mouthMat;
            }
            else if (n.Contains("eye_out"))
            {
                targetMat = corneaMat;
            }
            else if (n.Contains("eye"))
            {
                targetMat = eyeMat;
                eyeRefRend = rend;
            }
            else if (n.Contains("body"))
            {
                bodyRefRend = rend;
            }

            Material[] mats = new Material[Mathf.Max(1, rend.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = targetMat;
            rend.sharedMaterials = mats;

            // 27 canavarın aynı anda yüksek FPS ile çizilmesi için gölge ve probe yükünü azalt
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            rend.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            rend.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

            if (rend is SkinnedMeshRenderer smr)
            {
                smr.quality = SkinQuality.Bone2;
                smr.updateWhenOffscreen = false;
                smr.skinnedMotionVectors = false;
            }
        }

        // Boyutu minyon canavar boyuna (~0.98m) ve yönünü +Z ileriye hizala
        Bounds b = CalculateCharacterBounds(scalePivot);
        if (b.size.z > b.size.y * 1.3f && b.size.y < b.size.z * 0.6f)
        {
            scalePivot.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            b = CalculateCharacterBounds(scalePivot);
        }

        if (eyeRefRend != null && bodyRefRend != null)
        {
            Bounds eb = CalculateRendererBoundsInSpace(scalePivot.transform, eyeRefRend);
            Bounds bb = CalculateRendererBoundsInSpace(scalePivot.transform, bodyRefRend);
            if (eb.center.z < bb.center.z)
            {
                scalePivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * scalePivot.transform.localRotation;
                b = CalculateCharacterBounds(scalePivot);
            }
        }

        if (b.size.y > 0.001f)
        {
            float targetMinionHeight = 1.68f; // Gövdesi ~1.18m (insan boyunun ~%70'i), boynuz/gürz ~1.68m -> üstünden hala zıplanabilir
            float uniformScale = targetMinionHeight / b.size.y;
            scalePivot.transform.localScale = Vector3.one * uniformScale;

            Bounds scaledB = CalculateCharacterBounds(scalePivot);
            scalePivot.transform.localPosition = new Vector3(-scaledB.center.x, -scaledB.min.y, -scaledB.center.z);
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, MonsterPrefabPath);
        Object.DestroyImmediate(root);
        return savedPrefab;
    }

    private static void StripCamerasAndLights(GameObject root)
    {
        if (root == null) return;

        // URP AdditionalCameraData / AdditionalLightData bileşenlerini önce kaldır (yoksa Camera/Light silinemez)
        foreach (Component comp in root.GetComponentsInChildren<Component>(true))
        {
            if (comp == null) continue;
            string tName = comp.GetType().Name;
            if (tName == "UniversalAdditionalCameraData" || tName == "UniversalAdditionalLightData")
            {
                Object.DestroyImmediate(comp);
            }
        }

        foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
        {
            if (cam == null) continue;
            GameObject camGo = cam.gameObject;
            Object.DestroyImmediate(cam);
            if (camGo != root && camGo.transform.childCount == 0 && camGo.GetComponent<Renderer>() == null)
            {
                Object.DestroyImmediate(camGo);
            }
        }

        foreach (Light l in root.GetComponentsInChildren<Light>(true))
        {
            if (l == null) continue;
            GameObject lightGo = l.gameObject;
            Object.DestroyImmediate(l);
            if (lightGo != root && lightGo.transform.childCount == 0 && lightGo.GetComponent<Renderer>() == null)
            {
                Object.DestroyImmediate(lightGo);
            }
        }
    }

    private static Bounds CalculateCharacterBounds(GameObject root)
    {
        Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return new Bounds(Vector3.zero, Vector3.one);

        bool hasBounds = false;
        Bounds total = new Bounds();
        foreach (Renderer r in rends)
        {
            Mesh m = null;
            if (r is SkinnedMeshRenderer smr) m = smr.sharedMesh;
            else
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null) m = mf.sharedMesh;
            }

            if (m != null)
            {
                Bounds mb = m.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Vector3 wp = r.transform.TransformPoint(c + new Vector3(e.x * ix, e.y * iy, e.z * iz));
                    if (!hasBounds) { total = new Bounds(wp, Vector3.zero); hasBounds = true; }
                    else total.Encapsulate(wp);
                }
            }
            else
            {
                if (!hasBounds) { total = r.bounds; hasBounds = true; }
                else total.Encapsulate(r.bounds);
            }
        }
        return hasBounds ? total : new Bounds(Vector3.zero, Vector3.one);
    }

    private static Bounds CalculateRendererBoundsInSpace(Transform space, Renderer r)
    {
        Bounds b = r.bounds;
        Vector3 c = space.InverseTransformPoint(b.center);
        return new Bounds(c, b.size);
    }

    private static void RefreshOpenSceneEnemies(GameObject prefab)
    {
        if (SceneManager.GetActiveScene().name != "Map_10") return;

        Map10EnemyManager mgr = Object.FindFirstObjectByType<Map10EnemyManager>();
        if (mgr != null)
        {
            mgr.SetMonsterModelPrefab(prefab);
            EditorUtility.SetDirty(mgr);
        }

        Map10EnemyManager.AttachEnemies();
        foreach (Map10Enemy enemy in Object.FindObjectsByType<Map10Enemy>(FindObjectsSortMode.None))
        {
            if (enemy != null)
            {
                enemy.SetMonsterModelPrefab(prefab, true);
                EditorUtility.SetDirty(enemy);
            }
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
