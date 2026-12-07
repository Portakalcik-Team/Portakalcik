using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Map3 W09: slaytlardaki animasyon adimlarini Map_3 sahnesine kurar.
// 1) Oyuncu: Visual pivotu ayakta, Idle / Walk / CarryWalk / Jump klipleri, Animator, M3PlayerAnimator (Adim 2-17)
// 2) Oyun sonu: GameOverPanel'e Canvas Group ve GameOver_Show klibi, Unscaled Time (Adim 18-20)
// Iki kez calisirsa ikinci kurulumu yapmaz.
public static class M3W09AnimBuilder
{
    private const string Folder = "Assets/Project/Art/Map3_Animations";

    [MenuItem("Tools/Map3/Hafta 9 - 1 Oyuncu Animasyonu")]
    public static void BuildPlayer()
    {
        if (!SceneReady("Hafta 9 - Oyuncu")) return;

        GameObject player = GameObject.Find("Map3_Oyuncu");
        if (player == null) { Warn("Hafta 9 - Oyuncu", "Map3_Oyuncu bulunamadı."); return; }
        if (player.GetComponent<M3PlayerAnimator>() != null) { Warn("Hafta 9 - Oyuncu", "Oyuncu animasyonu zaten kurulu."); return; }

        // eski "Visual" aslinda gorunen kapsul: adi Body olur
        Transform body = player.transform.Find("Visual");
        Transform nose = player.transform.Find("Burun");
        if (body == null || nose == null) { Warn("Hafta 9 - Oyuncu", "Oyuncunun altında Visual ve Burun bekleniyordu."); return; }

        // ayak hizasi: kapsul boyunun yarisi kadar asagi
        float feet = player.GetComponent<CapsuleCollider>().height / 2f;

        EnsureFolder();

        // --- Klipler (Adim 4-6, 14) ---
        AnimationClip idle = NewClip("Map3_Courier_Idle", true);
        SetCurve(idle, typeof(Transform), "m_LocalScale.x", Key(0, 1), Key(1, 1));
        SetCurve(idle, typeof(Transform), "m_LocalScale.y", Key(0, 1), Key(0.5f, 1.05f), Key(1, 1));
        SetCurve(idle, typeof(Transform), "m_LocalScale.z", Key(0, 1), Key(1, 1));

        AnimationClip walk = NewClip("Map3_Courier_Walk", true);
        SetCurve(walk, typeof(Transform), "localEulerAnglesRaw.x", Key(0, 0), Key(1, 0));
        SetCurve(walk, typeof(Transform), "localEulerAnglesRaw.y", Key(0, 0), Key(1, 0));
        SetCurve(walk, typeof(Transform), "localEulerAnglesRaw.z", Key(0, 0), Key(0.25f, 6), Key(0.75f, -6), Key(1, 0));

        // kargo tasirken: daha genis sallanma, biraz cokmus govde
        AnimationClip carryWalk = NewClip("Map3_Courier_CarryWalk", true);
        SetCurve(carryWalk, typeof(Transform), "localEulerAnglesRaw.x", Key(0, 0), Key(1, 0));
        SetCurve(carryWalk, typeof(Transform), "localEulerAnglesRaw.y", Key(0, 0), Key(1, 0));
        SetCurve(carryWalk, typeof(Transform), "localEulerAnglesRaw.z", Key(0, 0), Key(0.25f, 10), Key(0.75f, -10), Key(1, 0));
        SetCurve(carryWalk, typeof(Transform), "m_LocalScale.x", Key(0, 1.05f), Key(1, 1.05f));
        SetCurve(carryWalk, typeof(Transform), "m_LocalScale.y", Key(0, 0.95f), Key(0.5f, 0.92f), Key(1, 0.95f));
        SetCurve(carryWalk, typeof(Transform), "m_LocalScale.z", Key(0, 1.05f), Key(1, 1.05f));

        AnimationClip jump = NewClip("Map3_Courier_Jump", false);   // ziplama bir kez olur
        SetCurve(jump, typeof(Transform), "m_LocalScale.x", Key(0, 0.8f), Key(0.333f, 1.15f), Key(1, 1));
        SetCurve(jump, typeof(Transform), "m_LocalScale.y", Key(0, 1.25f), Key(0.333f, 0.85f), Key(1, 1));
        SetCurve(jump, typeof(Transform), "m_LocalScale.z", Key(0, 0.8f), Key(0.333f, 1.15f), Key(1, 1));

        // --- Animator Controller (Adim 8, 9, 15) ---
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/Map3_Courier.controller");
        ctrl.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Carrying", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState sIdle = sm.AddState("Courier_Idle", new Vector3(300, 100, 0));
        sIdle.motion = idle;
        AnimatorState sWalk = sm.AddState("Courier_Walk", new Vector3(560, 100, 0));
        sWalk.motion = walk;
        sWalk.speed = 2f;                                   // saniyede iki adim
        AnimatorState sCarry = sm.AddState("Courier_CarryWalk", new Vector3(560, 220, 0));
        sCarry.motion = carryWalk;
        sCarry.speed = 1.5f;                                // agir: daha yavas adim
        AnimatorState sJump = sm.AddState("Courier_Jump", new Vector3(430, -40, 0));
        sJump.motion = jump;
        sJump.speed = 3f;                                   // butun ziplama 1/3 sn
        sm.defaultState = sIdle;

        // oyuncu kontrolde: Has Exit Time kapali, 0.1 sn gecis
        AnimatorStateTransition t = sIdle.AddTransition(sWalk);
        t.hasExitTime = false; t.duration = 0.1f;
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed");
        t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Carrying");

        t = sIdle.AddTransition(sCarry);
        t.hasExitTime = false; t.duration = 0.1f;
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed");
        t.AddCondition(AnimatorConditionMode.If, 0f, "Carrying");

        t = sCarry.AddTransition(sIdle);
        t.hasExitTime = false; t.duration = 0.1f;
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed");

        // yururken kargo alindi / birakildi
        t = sWalk.AddTransition(sCarry);
        t.hasExitTime = false; t.duration = 0.2f;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Carrying");

        t = sCarry.AddTransition(sWalk);
        t.hasExitTime = false; t.duration = 0.2f;
        t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Carrying");

        t = sWalk.AddTransition(sIdle);
        t.hasExitTime = false; t.duration = 0.1f;
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed");

        // nereden olursa olsun: Jump tetigi
        t = sm.AddAnyStateTransition(sJump);
        t.hasExitTime = false; t.duration = 0f;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        // ziplama sonuna kadar oynar, sonra Idle
        t = sJump.AddTransition(sIdle, true);

        // --- Hiyerarsi (Adim 2-3) ---
        Undo.SetCurrentGroupName("Map3 Hafta 9 Oyuncu Animasyonu");
        int undoGroup = Undo.GetCurrentGroup();

        Undo.RecordObject(body.gameObject, "Body");
        body.gameObject.name = "Body";

        GameObject visual = new GameObject("Visual");
        Undo.RegisterCreatedObjectUndo(visual, "Visual");
        visual.layer = player.layer;
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = new Vector3(0, -feet, 0);   // pivot ayakta
        visual.transform.SetSiblingIndex(0);

        // Body ve Burun Visual'a tasinir, dunyadaki yerleri degismez
        Undo.SetTransformParent(body, visual.transform, "Body");
        Undo.SetTransformParent(nose, visual.transform, "Burun");

        // Animator Visual'da; klipler oyuncuyu asla yurutmez (Adim 12)
        Animator animator = Undo.AddComponent<Animator>(visual);
        animator.runtimeAnimatorController = ctrl;
        animator.applyRootMotion = false;

        M3PlayerAnimator pa = Undo.AddComponent<M3PlayerAnimator>(player);
        SetRef(pa, "animator", animator);

        Finish(undoGroup, visual, "Hafta 9 oyuncu animasyonu kuruldu. Sahneyi Ctrl+S ile kaydet.");
    }

    [MenuItem("Tools/Map3/Hafta 9 - 2 Oyun Sonu Animasyonu")]
    public static void BuildGameOver()
    {
        if (!SceneReady("Hafta 9 - Oyun Sonu")) return;

        M3GameOver gameOver = Object.FindAnyObjectByType<M3GameOver>(FindObjectsInactive.Include);
        if (gameOver == null) { Warn("Hafta 9 - Oyun Sonu", "GameOverPanel (M3GameOver) bulunamadı. Önce Hafta 7 HUD Kur."); return; }
        GameObject panel = gameOver.gameObject;
        if (panel.GetComponent<Animator>() != null) { Warn("Hafta 9 - Oyun Sonu", "Oyun sonu animasyonu zaten kurulu."); return; }

        EnsureFolder();

        // 0:00 gorunmez ve kucuk, 1:00 tam (Adim 18)
        AnimationClip show = NewClip("Map3_GameOver_Show", false);
        SetCurve(show, typeof(CanvasGroup), "m_Alpha", Key(0, 0), Key(1, 1));
        SetCurve(show, typeof(RectTransform), "m_LocalScale.x", Key(0, 0.8f), Key(1, 1));
        SetCurve(show, typeof(RectTransform), "m_LocalScale.y", Key(0, 0.8f), Key(1, 1));
        SetCurve(show, typeof(RectTransform), "m_LocalScale.z", Key(0, 0.8f), Key(1, 1));

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/Map3_GameOverPanel.controller");
        AnimatorState sShow = ctrl.layers[0].stateMachine.AddState("GameOver_Show", new Vector3(300, 100, 0));
        sShow.motion = show;
        sShow.speed = 2f;                                   // yarim saniyede gelir
        ctrl.layers[0].stateMachine.defaultState = sShow;

        Undo.SetCurrentGroupName("Map3 Hafta 9 Oyun Sonu Animasyonu");
        int undoGroup = Undo.GetCurrentGroup();

        if (panel.GetComponent<CanvasGroup>() == null) Undo.AddComponent<CanvasGroup>(panel);
        Animator animator = Undo.AddComponent<Animator>(panel);
        animator.runtimeAnimatorController = ctrl;
        // oyun durunca (timeScale 0) de oynasin (Adim 20)
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;

        Finish(undoGroup, panel, "Hafta 9 oyun sonu animasyonu kuruldu. Sahneyi Ctrl+S ile kaydet.");
    }

    // Slayttaki "Stretch" maddeleri: inis basilmasi, skor yazisi ziplamasi, hiza gore yuruyus
    [MenuItem("Tools/Map3/Hafta 9 - 3 Ekstralar")]
    public static void BuildExtras()
    {
        if (!SceneReady("Hafta 9 - Ekstralar")) return;

        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "/Map3_Courier.controller");
        if (ctrl == null) { Warn("Hafta 9 - Ekstralar", "Önce Hafta 9 - 1 Oyuncu Animasyonu menüsünü çalıştır."); return; }
        foreach (AnimatorControllerParameter p in ctrl.parameters)
            if (p.name == "Land") { Warn("Hafta 9 - Ekstralar", "Ekstralar zaten kurulu."); return; }

        M3Round round = Object.FindAnyObjectByType<M3Round>();
        if (round == null) { Warn("Hafta 9 - Ekstralar", "M3Round bulunamadı."); return; }
        SerializedObject roundSo = new SerializedObject(round);
        Object scoreObj = roundSo.FindProperty("scoreText").objectReferenceValue;
        if (scoreObj == null) { Warn("Hafta 9 - Ekstralar", "M3Round'da Score Text bağlı değil."); return; }
        GameObject scoreGo = ((Component)scoreObj).gameObject;

        // 1) inis: yere degince genis ve basik, sonra normal
        AnimationClip land = NewClip("Map3_Courier_Land", false);
        SetCurve(land, typeof(Transform), "m_LocalScale.x", Key(0, 1.2f), Key(1, 1));
        SetCurve(land, typeof(Transform), "m_LocalScale.y", Key(0, 0.8f), Key(1, 1));
        SetCurve(land, typeof(Transform), "m_LocalScale.z", Key(0, 1.2f), Key(1, 1));

        ctrl.AddParameter("Land", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState sIdle = null, sWalk = null, sCarry = null;
        foreach (ChildAnimatorState c in sm.states)
        {
            if (c.state.name == "Courier_Idle") sIdle = c.state;
            if (c.state.name == "Courier_Walk") sWalk = c.state;
            if (c.state.name == "Courier_CarryWalk") sCarry = c.state;
        }

        AnimatorState sLand = sm.AddState("Courier_Land", new Vector3(300, 220, 0));
        sLand.motion = land;
        sLand.speed = 4f;                                   // 1/4 sn

        AnimatorStateTransition t = sm.AddAnyStateTransition(sLand);
        t.hasExitTime = false; t.duration = 0f;
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Land");

        t = sLand.AddTransition(sIdle, true);              // basilma bitince Idle

        // 3) yuruyus hizi MoveSpeed ile artar (state Multiplier)
        sWalk.speed = 0.4f;                                 // 5 m/s -> 2 adim/sn
        sWalk.speedParameterActive = true;
        sWalk.speedParameter = "MoveSpeed";
        if (sCarry != null)
        {
            sCarry.speed = 0.3f;                            // agir: 5 m/s -> 1.5
            sCarry.speedParameterActive = true;
            sCarry.speedParameter = "MoveSpeed";
        }
        EditorUtility.SetDirty(ctrl);

        // 2) skor yazisi: puan gelince buyuyup yerine oturur
        AnimationClip pop = NewClip("Map3_Score_Pop", false);
        SetCurve(pop, typeof(RectTransform), "m_LocalScale.x", Key(0, 1.4f), Key(1, 1));
        SetCurve(pop, typeof(RectTransform), "m_LocalScale.y", Key(0, 1.4f), Key(1, 1));
        SetCurve(pop, typeof(RectTransform), "m_LocalScale.z", Key(0, 1), Key(1, 1));

        AnimatorController scoreCtrl = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/Map3_ScoreText.controller");
        scoreCtrl.AddParameter("Pop", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine ssm = scoreCtrl.layers[0].stateMachine;
        AnimatorState sRest = ssm.AddState("Rest", new Vector3(300, 100, 0));   // bos: yazi normal
        AnimatorState sPop = ssm.AddState("Score_Pop", new Vector3(300, 220, 0));
        sPop.motion = pop;
        sPop.speed = 3f;                                    // 1/3 sn
        ssm.defaultState = sRest;
        t = ssm.AddAnyStateTransition(sPop);
        t.hasExitTime = false; t.duration = 0f;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Pop");
        t = sPop.AddTransition(sRest, true);
        t.exitTime = 1f; t.duration = 0f;

        Undo.SetCurrentGroupName("Map3 Hafta 9 Ekstralar");
        int undoGroup = Undo.GetCurrentGroup();

        // yazi kendi ortasindan buyusun: pivot sol-orta, yeri ayni kalir
        RectTransform rt = scoreGo.GetComponent<RectTransform>();
        Undo.RecordObject(rt, "Pivot");
        Vector2 newPivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition += Vector2.Scale(newPivot - rt.pivot, rt.rect.size);
        rt.pivot = newPivot;

        Animator scoreAnim = Undo.AddComponent<Animator>(scoreGo);
        scoreAnim.runtimeAnimatorController = scoreCtrl;
        SetRef(round, "scoreAnim", scoreAnim);

        Finish(undoGroup, scoreGo, "Hafta 9 ekstralar kuruldu. Sahneyi Ctrl+S ile kaydet.");
    }

    // ---------- yardimcilar ----------

    private static bool SceneReady(string title)
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "Map_3")
        {
            Warn(title, "Play modundan çık ve Map_3 sahnesini aç.");
            return false;
        }
        return true;
    }

    private static void Warn(string title, string msg)
    {
        EditorUtility.DisplayDialog(title, msg, "Tamam");
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Project/Art", "Map3_Animations");
    }

    private static AnimationClip NewClip(string name, bool loop)
    {
        string path = Folder + "/" + name + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            clip.frameRate = 60;
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.ClearCurves();
        AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        return clip;
    }

    private static Keyframe Key(float time, float value)
    {
        return new Keyframe(time, value);
    }

    private static void SetCurve(AnimationClip clip, System.Type type, string prop, params Keyframe[] keys)
    {
        AnimationCurve curve = new AnimationCurve(keys);
        for (int i = 0; i < keys.Length; i++)
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
        for (int i = 0; i < keys.Length; i++)
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", type, prop), curve);
        EditorUtility.SetDirty(clip);
    }

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    private static void Finish(int undoGroup, GameObject select, string log)
    {
        AssetDatabase.SaveAssets();
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = select;
        Debug.Log(log);
    }
}
