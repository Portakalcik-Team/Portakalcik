using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class M10AnimAssetBuilder
{
    private const string AnimFolder = "Assets/Project/Art/M10_Anim";
    private const string TreeClipPath = AnimFolder + "/Agac_Sallan.anim";
    private const string TreeCtrlPath = AnimFolder + "/M10_Agac.controller";
    private const string MandarinClipPath = AnimFolder + "/Mandalina_Salin.anim";
    private const string MandarinCtrlPath = AnimFolder + "/M10_Mandalina.controller";

    static M10AnimAssetBuilder()
    {
        EditorApplication.delayCall += EnsureAllOnLoad;
    }

    private static void EnsureAllOnLoad()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            return;

        if (NeedsRebuild(TreeCtrlPath, TreeClipPath) || NeedsRebuild(MandarinCtrlPath, MandarinClipPath))
        {
            RebuildAll();
        }
    }

    [MenuItem("Map10/Salinim Animasyonlarini Yenile")]
    public static void RebuildAll()
    {
        if (!AssetDatabase.IsValidFolder(AnimFolder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Project/Art"))
                AssetDatabase.CreateFolder("Assets/Project", "Art");
            AssetDatabase.CreateFolder("Assets/Project/Art", "M10_Anim");
        }

        AnimationClip treeClip = BuildTreeClip();
        SaveClipPreservingGuid(treeClip, TreeClipPath);

        AnimationClip mandarinClip = BuildMandarinClip();
        SaveClipPreservingGuid(mandarinClip, MandarinClipPath);

        AnimationClip loadedTreeClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(TreeClipPath);
        AnimationClip loadedMandarinClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(MandarinClipPath);

        BuildControllerPreservingGuid(TreeCtrlPath, "Agac_Sallan", loadedTreeClip);
        BuildControllerPreservingGuid(MandarinCtrlPath, "Mandalina_Salin", loadedMandarinClip);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        RefreshOpenMap10Objects();
        Debug.Log("[Map10] Agac ve Eldeki Mandalina salinim animasyonlari Unity icinde olusturuldu/yenilendi.");
    }

    private static bool NeedsRebuild(string ctrlPath, string clipPath)
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
        if (ctrl == null || ctrl.layers == null || ctrl.layers.Length == 0)
            return true;

        AnimatorControllerLayer layer = ctrl.layers[0];
        if (layer.syncedLayerIndex != -1)
            return true;

        if (layer.stateMachine == null || layer.stateMachine.defaultState == null)
            return true;

        AnimationClip clip = layer.stateMachine.defaultState.motion as AnimationClip;
        if (clip == null)
            return true;

        if (AnimationUtility.GetCurveBindings(clip).Length == 0)
            return true;

        AnimationClip assetClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (assetClip == null || AnimationUtility.GetCurveBindings(assetClip).Length == 0)
            return true;

        return false;
    }

    private static AnimationClip BuildTreeClip()
    {
        AnimationClip clip = new AnimationClip { name = "Agac_Sallan" };

        // Ruzgarda yumusak ve gorunur salinim (4 sn dongu, son kare ilk kare ile esit)
        AnimationCurve rotX = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 1.5f),
            new Keyframe(2f, 0f),
            new Keyframe(3f, -1.5f),
            new Keyframe(4f, 0f)
        );
        AnimationCurve rotY = AnimationCurve.Constant(0f, 4f, 0f);
        AnimationCurve rotZ = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 3f),
            new Keyframe(2f, 0f),
            new Keyframe(3f, -3f),
            new Keyframe(4f, 0f)
        );

        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.x"), rotX);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y"), rotY);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.z"), rotZ);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        clip.EnsureQuaternionContinuity();
        return clip;
    }

    private static AnimationClip BuildMandarinClip()
    {
        AnimationClip clip = new AnimationClip { name = "Mandalina_Salin" };

        AnimationCurve posX = AnimationCurve.Constant(0f, 2f, 0f);
        AnimationCurve posY = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.5f, 0.02f),
            new Keyframe(1f, 0f),
            new Keyframe(1.5f, 0.02f),
            new Keyframe(2f, 0f)
        );
        AnimationCurve posZ = AnimationCurve.Constant(0f, 2f, 0f);

        AnimationCurve rotX = AnimationCurve.Constant(0f, 2f, 0f);
        AnimationCurve rotY = AnimationCurve.Constant(0f, 2f, 0f);
        AnimationCurve rotZ = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.5f, 4f),
            new Keyframe(1f, 0f),
            new Keyframe(1.5f, -4f),
            new Keyframe(2f, 0f)
        );

        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.x"), posX);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.y"), posY);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.z"), posZ);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.x"), rotX);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y"), rotY);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.z"), rotZ);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        clip.EnsureQuaternionContinuity();
        return clip;
    }

    private static void SaveClipPreservingGuid(AnimationClip clip, string targetPath)
    {
        string tmpPath = AnimFolder + "/_tmp_" + Path.GetFileName(targetPath);
        if (AssetDatabase.LoadAssetAtPath<Object>(tmpPath) != null)
            AssetDatabase.DeleteAsset(tmpPath);

        AssetDatabase.CreateAsset(clip, tmpPath);
        AssetDatabase.SaveAssets();

        if (File.Exists(targetPath))
        {
            File.Copy(tmpPath, targetPath, true);
            AssetDatabase.DeleteAsset(tmpPath);
            AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceSynchronousImport);
        }
        else
        {
            AssetDatabase.MoveAsset(tmpPath, targetPath);
        }
    }

    private static void BuildControllerPreservingGuid(string targetPath, string stateName, AnimationClip motionClip)
    {
        string tmpPath = AnimFolder + "/_tmp_" + Path.GetFileName(targetPath);
        if (AssetDatabase.LoadAssetAtPath<Object>(tmpPath) != null)
            AssetDatabase.DeleteAsset(tmpPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(tmpPath);
        controller.name = Path.GetFileNameWithoutExtension(targetPath);
        AnimatorControllerLayer[] layers = controller.layers;
        layers[0].syncedLayerIndex = -1;
        controller.layers = layers;

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState state = sm.AddState(stateName);
        state.motion = motionClip;
        sm.defaultState = state;

        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(sm);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        if (File.Exists(targetPath))
        {
            File.Copy(tmpPath, targetPath, true);
            AssetDatabase.DeleteAsset(tmpPath);
            AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceSynchronousImport);
        }
        else
        {
            AssetDatabase.MoveAsset(tmpPath, targetPath);
        }
    }

    private static void RefreshOpenMap10Objects()
    {
        if (SceneManager.GetActiveScene().name != "Map_10")
            return;

        RuntimeAnimatorController treeCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(TreeCtrlPath);
        if (treeCtrl != null)
        {
            foreach (Map10Tree tree in Object.FindObjectsByType<Map10Tree>(FindObjectsSortMode.None))
            {
                if (tree != null) tree.SetSwayController(treeCtrl);
            }
        }
    }
}
