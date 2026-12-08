#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Map 7 · Hafta 9: Oyuncu animasyonları (ayak pivotlu Visual, Idle/Walk/Jump/Hit klipleri, Map7_Player.controller,
// Map7_PlayerAnimator) ve bitiş ekranı animasyonu (CanvasGroup, Map7_GameOver_Show, Unscaled Time) kurulumu.
// İki kez çalıştırılsa da bozmaz; tüm üretilen dosyalar Map7_ öneklidir.
public static class Map7_Week9Setup
{
    private const string AnimDir = "Assets/Project/Art/Map7_Animations";
    private const string PlayerPrefabPath = "Assets/Project/Art/Prefabs/Map7_OsmanEmre/Player_Prefab.prefab";

    [MenuItem("Tools/Map7/Hafta 9 Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_7")
        {
            EditorUtility.DisplayDialog("Map7 Hafta 9 Kur", "Play modundan çık ve Map_7 sahnesini aç.", "Tamam");
            return;
        }

        EnsureFolder("Assets/Project", "Art");
        EnsureFolder("Assets/Project/Art", "Map7_Animations");

        // 1) Oyuncu klipleri (.anim) ve Map7_Player.controller
        AnimationClip idleClip = BuildIdleClip(AnimDir + "/Map7_Player_Idle.anim");
        AnimationClip walkClip = BuildWalkClip(AnimDir + "/Map7_Player_Walk.anim");
        AnimationClip jumpClip = BuildJumpClip(AnimDir + "/Map7_Player_Jump.anim");
        AnimationClip hitClip  = BuildHitClip(AnimDir + "/Map7_Player_Hit.anim");
        AnimatorController playerCtrl = BuildPlayerController(
            AnimDir + "/Map7_Player.controller", idleClip, walkClip, jumpClip, hitClip);

        // 2) Bitiş ekranı klibi (.anim) ve Map7_GameOverPanel.controller
        AnimationClip gameOverClip = BuildGameOverClip(AnimDir + "/Map7_GameOver_Show.anim");
        AnimatorController panelCtrl = BuildGameOverController(
            AnimDir + "/Map7_GameOverPanel.controller", gameOverClip);

        // 3) Player_Prefab: Visual pivotunu ayaklara (0, -1, 0) al, Animator ve Map7_PlayerAnimator bağla
        SetupPlayerPrefab(playerCtrl);

        // 4) Sahnede önceden duran bir Player objesi varsa onu da güncelle
        SetupScenePlayerIfPresent(playerCtrl);

        // 5) Map_7 sahnesindeki GameOverPanel: CanvasGroup + Animator (Unscaled Time)
        SetupGameOverPanelInScene(panelCtrl);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Map7] Hafta 9 kurulumu tamamlandı (klipler, controller'lar, ayak pivotlu Visual ve Unscaled Time GameOverPanel). Sahneyi Ctrl+S ile kaydet.");
    }

    // ---------- Klipler ----------

    // Slayt 18: Dururken nefes alıp verme (Scale Y: 1 -> 1.05 -> 1, Loop Time açık)
    static AnimationClip BuildIdleClip(string path)
    {
        AnimationClip clip = CreateOrClearClip(path, true);

        AnimationCurve one = ConstantCurve(1f);
        AnimationCurve breathe = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.5f, 1.05f),
            new Keyframe(1f, 1f));
        SmoothAll(breathe);

        SetScaleCurves(clip, "", one, breathe, one);
        SetRotationSampled(clip, "", t => Vector3.zero);
        SetRotationSampled(clip, "LegL", t => Vector3.zero);
        SetRotationSampled(clip, "LegR", t => Vector3.zero);
        SetRotationSampled(clip, "ArmL", t => Vector3.zero);
        SetRotationSampled(clip, "ArmR", t => Vector3.zero);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Slayt 20: Yürürken sağa-sola salınma (Rotation Z: +6 / -6) + kaşifin kol/bacak adımları (Loop Time açık)
    static AnimationClip BuildWalkClip(string path)
    {
        AnimationClip clip = CreateOrClearClip(path, true);

        AnimationCurve one = ConstantCurve(1f);
        SetScaleCurves(clip, "", one, one, one);

        SetRotationSampled(clip, "", t => new Vector3(0f, 0f, Mathf.Sin(t * Mathf.PI * 2f) * 6f));
        SetRotationSampled(clip, "LegL", t => new Vector3(Mathf.Sin(t * Mathf.PI * 2f) * 32f, 0f, 0f));
        SetRotationSampled(clip, "LegR", t => new Vector3(-Mathf.Sin(t * Mathf.PI * 2f) * 32f, 0f, 0f));
        SetRotationSampled(clip, "ArmL", t => new Vector3(-Mathf.Sin(t * Mathf.PI * 2f) * 24f, 0f, 0f));
        SetRotationSampled(clip, "ArmR", t => new Vector3(Mathf.Sin(t * Mathf.PI * 2f) * 12f, 0f, 0f));

        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Slayt 34: Zıplama Stretch & Squash (0:00 -> 0.8, 1.25, 0.8 | 0:20 -> 1.15, 0.85, 1.15 | 1:00 -> 1, 1, 1; Loop Time kapalı)
    static AnimationClip BuildJumpClip(string path)
    {
        AnimationClip clip = CreateOrClearClip(path, false);

        AnimationCurve sx = new AnimationCurve(
            new Keyframe(0f, 0.8f),
            new Keyframe(20f / 60f, 1.15f),
            new Keyframe(1f, 1f));
        AnimationCurve sy = new AnimationCurve(
            new Keyframe(0f, 1.25f),
            new Keyframe(20f / 60f, 0.85f),
            new Keyframe(1f, 1f));
        SmoothAll(sx);
        SmoothAll(sy);

        SetScaleCurves(clip, "", sx, sy, sx);
        SetRotationSampled(clip, "", t => Vector3.zero);
        SetRotationSampled(clip, "ArmL", t => new Vector3(-25f * (1f - t), 0f, -18f * (1f - t)));
        SetRotationSampled(clip, "ArmR", t => new Vector3(-15f * (1f - t), 0f, 15f * (1f - t)));

        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Slayt 47 (Seçmeli 4. klip — Collect & Survive: düşman çarpınca irkilme / Hit trigger, Loop Time kapalı)
    static AnimationClip BuildHitClip(string path)
    {
        AnimationClip clip = CreateOrClearClip(path, false);

        AnimationCurve sx = new AnimationCurve(
            new Keyframe(0f, 1.16f),
            new Keyframe(0.35f, 0.94f),
            new Keyframe(1f, 1f));
        AnimationCurve sy = new AnimationCurve(
            new Keyframe(0f, 0.84f),
            new Keyframe(0.35f, 1.06f),
            new Keyframe(1f, 1f));
        SmoothAll(sx);
        SmoothAll(sy);

        SetScaleCurves(clip, "", sx, sy, sx);
        SetRotationSampled(clip, "", t =>
        {
            float pitch = t < 0.25f
                ? Mathf.Lerp(0f, -18f, t / 0.25f)
                : Mathf.Lerp(-18f, 0f, (t - 0.25f) / 0.75f);
            return new Vector3(pitch, 0f, 0f);
        });

        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Slayt 40: Bitiş ekranı fade-in + büyüme (Alpha 0 -> 1, Scale 0.8 -> 1, Loop Time kapalı)
    static AnimationClip BuildGameOverClip(string path)
    {
        AnimationClip clip = CreateOrClearClip(path, false);

        AnimationCurve alpha = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));
        AnimationCurve scale = new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(1f, 1f));
        SmoothAll(alpha);
        SmoothAll(scale);

        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(CanvasGroup), "m_Alpha"), alpha);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_LocalScale.x"), scale);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_LocalScale.y"), scale);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_LocalScale.z"), scale);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    // ---------- Animator Controller'lar ----------

    static AnimatorController BuildPlayerController(string path,
        AnimationClip idleClip, AnimationClip walkClip, AnimationClip jumpClip, AnimationClip hitClip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            AssetDatabase.DeleteAsset(path);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState idle = sm.AddState("Map7_Player_Idle", new Vector3(280f, 120f, 0f));
        idle.motion = idleClip;
        idle.speed = 1f;
        sm.defaultState = idle;

        AnimatorState walk = sm.AddState("Map7_Player_Walk", new Vector3(560f, 120f, 0f));
        walk.motion = walkClip;
        walk.speed = 2f;   // Slayt 24: saniyede iki adım/salınım

        AnimatorState jump = sm.AddState("Map7_Player_Jump", new Vector3(280f, 10f, 0f));
        jump.motion = jumpClip;
        jump.speed = 3f;   // Slayt 35: tüm zıplama klibi 1/3 saniyede biter

        AnimatorState hit = sm.AddState("Map7_Player_Hit", new Vector3(560f, 10f, 0f));
        hit.motion = hitClip;
        hit.speed = 2.5f;

        // Slayt 25: Idle <-> Walk (Has Exit Time kapalı, 0.1 sn geçiş, eşik 0.5)
        AnimatorStateTransition toWalk = idle.AddTransition(walk);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.1f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed");

        AnimatorStateTransition toIdle = walk.AddTransition(idle);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.1f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed");

        // Slayt 35: Any State -> Jump (Has Exit Time kapalı, 0 sn) ve Jump -> Idle (Has Exit Time açık)
        AnimatorStateTransition anyJump = sm.AddAnyStateTransition(jump);
        anyJump.hasExitTime = false;
        anyJump.duration = 0f;
        anyJump.canTransitionToSelf = false;
        anyJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        AnimatorStateTransition jumpDone = jump.AddTransition(idle);
        jumpDone.hasExitTime = true;
        jumpDone.exitTime = 0.95f;
        jumpDone.duration = 0.08f;

        // Slayt 47: Any State -> Hit (düşman çarpınca irkilme) ve Hit -> Idle
        AnimatorStateTransition anyHit = sm.AddAnyStateTransition(hit);
        anyHit.hasExitTime = false;
        anyHit.duration = 0.05f;
        anyHit.canTransitionToSelf = false;
        anyHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");

        AnimatorStateTransition hitDone = hit.AddTransition(idle);
        hitDone.hasExitTime = true;
        hitDone.exitTime = 0.95f;
        hitDone.duration = 0.1f;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static AnimatorController BuildGameOverController(string path, AnimationClip showClip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            AssetDatabase.DeleteAsset(path);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState show = sm.AddState("Map7_GameOver_Show", new Vector3(300f, 110f, 0f));
        show.motion = showClip;
        show.speed = 2f;   // Slayt 40: 0.5 saniyede belirir
        sm.defaultState = show;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    // ---------- Prefab ve Sahne Bağlantıları ----------

    static void SetupPlayerPrefab(AnimatorController playerCtrl)
    {
        GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefabAsset == null)
        {
            Debug.LogError("[Map7] Player_Prefab bulunamadı: " + PlayerPrefabPath);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            WirePlayerHierarchy(root, playerCtrl);
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Debug.Log("[Map7] Player_Prefab güncellendi: Visual (0,-1,0), Animator ve Map7_PlayerAnimator bağlandı.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void SetupScenePlayerIfPresent(AnimatorController playerCtrl)
    {
        foreach (Map7_PlayerLook pl in Object.FindObjectsByType<Map7_PlayerLook>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            WirePlayerHierarchy(pl.gameObject, playerCtrl);
            EditorUtility.SetDirty(pl.gameObject);
        }
    }

    static void WirePlayerHierarchy(GameObject root, AnimatorController playerCtrl)
    {
        Map7_PlayerLook look = root.GetComponent<Map7_PlayerLook>();
        if (look == null) look = root.AddComponent<Map7_PlayerLook>();
        look.Build();   // Visual'ı (0, -1, 0) ayak pivotuyla yeniden kurar

        Transform vis = root.transform.Find("Visual");
        if (vis == null) return;

        Animator anim = vis.GetComponent<Animator>();
        if (anim == null) anim = vis.gameObject.AddComponent<Animator>();
        anim.runtimeAnimatorController = playerCtrl;
        anim.applyRootMotion = false;   // Slayt 31: klipler asla kök fiziği hareket ettirmemeli
        anim.updateMode = AnimatorUpdateMode.Normal;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        Map7_PlayerAnimator pa = root.GetComponent<Map7_PlayerAnimator>();
        if (pa == null) pa = root.AddComponent<Map7_PlayerAnimator>();
        SerializedObject so = new SerializedObject(pa);
        so.FindProperty("animator").objectReferenceValue = anim;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetupGameOverPanelInScene(AnimatorController panelCtrl)
    {
        Map7_GameOver goScript = Object.FindFirstObjectByType<Map7_GameOver>(FindObjectsInactive.Include);
        if (goScript == null)
        {
            // Sahnede henüz W07 HUD yoksa önce onu kur
            Map7_Week7Setup.Run();
            goScript = Object.FindFirstObjectByType<Map7_GameOver>(FindObjectsInactive.Include);
        }
        if (goScript == null)
        {
            Debug.LogWarning("[Map7] GameOverPanel sahnede bulunamadı.");
            return;
        }

        GameObject panel = goScript.gameObject;

        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = Undo.AddComponent<CanvasGroup>(panel);
        cg.alpha = 1f;
        cg.interactable = true;
        cg.blocksRaycasts = true;

        Animator anim = panel.GetComponent<Animator>();
        if (anim == null) anim = Undo.AddComponent<Animator>(panel);
        anim.runtimeAnimatorController = panelCtrl;
        anim.applyRootMotion = false;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;   // Slayt 42–43: Time.timeScale = 0 iken çalışır!

        panel.SetActive(false);   // Tur bitene kadar gizli kalmalı
        EditorUtility.SetDirty(panel);
    }

    // ---------- Yardımcılar ----------

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    static AnimationClip CreateOrClearClip(string path, bool loop)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        else
        {
            clip.ClearCurves();
        }

        clip.frameRate = 60f;
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    static AnimationCurve ConstantCurve(float value)
    {
        return new AnimationCurve(new Keyframe(0f, value), new Keyframe(1f, value));
    }

    static void SmoothAll(AnimationCurve curve)
    {
        for (int i = 0; i < curve.length; i++)
            AnimationUtility.SetKeyBroken(curve, i, false);
    }

    static void SetScaleCurves(AnimationClip clip, string relativePath, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(relativePath, typeof(Transform), "m_LocalScale.x"), x);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(relativePath, typeof(Transform), "m_LocalScale.y"), y);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(relativePath, typeof(Transform), "m_LocalScale.z"), z);
    }

    static void SetRotationSampled(AnimationClip clip, string relativePath, System.Func<float, Vector3> eulerAtNormalizedTime)
    {
        const int samples = 16;
        AnimationCurve qx = new AnimationCurve();
        AnimationCurve qy = new AnimationCurve();
        AnimationCurve qz = new AnimationCurve();
        AnimationCurve qw = new AnimationCurve();

        Quaternion prev = Quaternion.identity;
        for (int i = 0; i <= samples; i++)
        {
            float t = i / (float)samples;
            Quaternion q = Quaternion.Euler(eulerAtNormalizedTime(t));
            if (i > 0 && Quaternion.Dot(prev, q) < 0f)
                q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            prev = q;

            qx.AddKey(t, q.x);
            qy.AddKey(t, q.y);
            qz.AddKey(t, q.z);
            qw.AddKey(t, q.w);
        }

        clip.SetCurve(relativePath, typeof(Transform), "localRotation.x", qx);
        clip.SetCurve(relativePath, typeof(Transform), "localRotation.y", qy);
        clip.SetCurve(relativePath, typeof(Transform), "localRotation.z", qz);
        clip.SetCurve(relativePath, typeof(Transform), "localRotation.w", qw);
        clip.EnsureQuaternionContinuity();
    }
}
#endif
