using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Map4 · Hafta 9: ayakta pivotlu Visual, Idle/Walk/CarryWalk/Jump klipleri, oyuncu Animator'ı
// ve Unscaled Time ile beliren bitiş ekranı. İki kez çalışsa da bozmaz.
public static class M4Week9Setup
{
    private const string AnimDir = "Assets/Project/Art/Animations/Map4";
    private const string PlayerCtrlPath = AnimDir + "/M4_Player.controller";
    private const string PanelCtrlPath = AnimDir + "/M4_GameOverPanel.controller";

    [MenuItem("Tools/Map4/Hafta 9 Animasyon Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_4")
        {
            EditorUtility.DisplayDialog("Hafta 9 Kur", "Play modundan çık ve Map_4 sahnesini aç.", "Tamam");
            return;
        }

        M4PlayerMove player = Object.FindAnyObjectByType<M4PlayerMove>();
        M4GameOver gameOver = Object.FindAnyObjectByType<M4GameOver>(FindObjectsInactive.Include);
        if (player == null || gameOver == null)
        {
            EditorUtility.DisplayDialog("Hafta 9 Kur", "Sahnede M4PlayerMove veya M4GameOver bulunamadı.", "Tamam");
            return;
        }

        Undo.SetCurrentGroupName("Map4 Hafta 9 Kur");
        int undoGroup = Undo.GetCurrentGroup();

        // a. klasör ve klipler (slayttaki değerler)
        EnsureFolder("Assets/Project/Art", "Animations");
        EnsureFolder("Assets/Project/Art/Animations", "Map4");

        AnimationClip idle = MakeClip("M4_Idle", true);
        Key(idle, typeof(Transform), "m_LocalScale.x", 0f, 1f, 1f, 1f);
        Key(idle, typeof(Transform), "m_LocalScale.y", 0f, 1f, 0.5f, 1.05f, 1f, 1f);   // nefes alır
        Key(idle, typeof(Transform), "m_LocalScale.z", 0f, 1f, 1f, 1f);

        AnimationClip walk = MakeClip("M4_Walk", true);
        Key(walk, typeof(Transform), "localEulerAnglesRaw.x", 0f, 0f, 1f, 0f);
        Key(walk, typeof(Transform), "localEulerAnglesRaw.y", 0f, 0f, 1f, 0f);
        Key(walk, typeof(Transform), "localEulerAnglesRaw.z", 0f, 0f, 0.25f, 6f, 0.75f, -6f, 1f, 0f);   // yalpalar

        // yük taşırken: daha alçak, daha geniş, ağır ağır yalpalar
        AnimationClip carryWalk = MakeClip("M4_CarryWalk", true);
        Key(carryWalk, typeof(Transform), "localEulerAnglesRaw.x", 0f, 0f, 1f, 0f);
        Key(carryWalk, typeof(Transform), "localEulerAnglesRaw.y", 0f, 0f, 1f, 0f);
        Key(carryWalk, typeof(Transform), "localEulerAnglesRaw.z", 0f, 0f, 0.25f, 4f, 0.75f, -4f, 1f, 0f);
        Key(carryWalk, typeof(Transform), "m_LocalScale.x", 0f, 1.05f, 1f, 1.05f);
        Key(carryWalk, typeof(Transform), "m_LocalScale.y", 0f, 0.92f, 0.25f, 0.87f, 0.5f, 0.92f, 0.75f, 0.87f, 1f, 0.92f);
        Key(carryWalk, typeof(Transform), "m_LocalScale.z", 0f, 1.05f, 1f, 1.05f);

        // 0:00 uzar (0.8 × 1.25), 0:20 basılır (1.15 × 0.85), 1:00 dinlenir
        AnimationClip jump = MakeClip("M4_Jump", false);
        Key(jump, typeof(Transform), "m_LocalScale.x", 0f, 0.8f, 20f / 60f, 1.15f, 1f, 1f);
        Key(jump, typeof(Transform), "m_LocalScale.y", 0f, 1.25f, 20f / 60f, 0.85f, 1f, 1f);
        Key(jump, typeof(Transform), "m_LocalScale.z", 0f, 0.8f, 20f / 60f, 1.15f, 1f, 1f);

        AnimationClip show = MakeClip("M4_GameOver_Show", false);
        Key(show, typeof(CanvasGroup), "m_Alpha", 0f, 0f, 1f, 1f);
        Key(show, typeof(RectTransform), "m_LocalScale.x", 0f, 0.8f, 1f, 1f);
        Key(show, typeof(RectTransform), "m_LocalScale.y", 0f, 0.8f, 1f, 1f);
        Key(show, typeof(RectTransform), "m_LocalScale.z", 0f, 0.8f, 1f, 1f);

        // b. controller'lar
        AnimatorController playerCtrl = MakePlayerController(idle, walk, carryWalk, jump);
        AnimatorController panelCtrl = MakePanelController(show);

        // c. oyuncu: fizik kökte, görünüş Visual'da
        Transform visual = BuildVisual(player.transform);

        Animator anim = visual.GetComponent<Animator>();
        if (anim == null) anim = Undo.AddComponent<Animator>(visual.gameObject);
        Undo.RecordObject(anim, "Animator");
        anim.runtimeAnimatorController = playerCtrl;
        anim.applyRootMotion = false;   // klipler kuryeyi asla yerinden oynatmaz
        anim.updateMode = AnimatorUpdateMode.Normal;

        M4PlayerAnimator playerAnim = player.GetComponent<M4PlayerAnimator>();
        if (playerAnim == null) playerAnim = Undo.AddComponent<M4PlayerAnimator>(player.gameObject);
        SerializedObject so = new SerializedObject(playerAnim);
        so.FindProperty("animator").objectReferenceValue = anim;
        so.ApplyModifiedProperties();

        // d. bitiş ekranı: Canvas Group + oyun durunca da çalışan Animator
        GameObject panel = gameOver.gameObject;
        if (panel.GetComponent<CanvasGroup>() == null) Undo.AddComponent<CanvasGroup>(panel);
        Animator panelAnim = panel.GetComponent<Animator>();
        if (panelAnim == null) panelAnim = Undo.AddComponent<Animator>(panel);
        Undo.RecordObject(panelAnim, "Animator");
        panelAnim.runtimeAnimatorController = panelCtrl;
        panelAnim.applyRootMotion = false;
        panelAnim.updateMode = AnimatorUpdateMode.UnscaledTime;   // timeScale 0'da da oynar

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = visual.gameObject;
        Debug.Log("Map4 Hafta 9: Visual, klipler ve Animator'lar kuruldu. Ctrl+S ile sahneyi kaydet.");
    }

    // Player kökü (1,2,1) ölçekliydi: dönen bir Visual bu kökün altında gövdeyi eğerdi (shear).
    // Kökü 1,1,1 yapıp boyu Collider'a ve Body'ye veriyoruz; dünyada her şey aynı yerde kalır.
    private static Transform BuildVisual(Transform root)
    {
        Transform existing = root.Find("Visual");
        if (existing != null) return existing;

        BoxCollider box = root.GetComponent<BoxCollider>();
        MeshRenderer rootRenderer = root.GetComponent<MeshRenderer>();
        MeshFilter rootFilter = root.GetComponent<MeshFilter>();
        Transform head = root.Find("Head");
        Transform nose = root.Find("Nose");

        Vector3 rootScale = root.localScale;
        Vector3 headPos = head != null ? head.position : Vector3.zero;
        Vector3 nosePos = nose != null ? nose.position : Vector3.zero;
        Quaternion noseRot = nose != null ? nose.rotation : Quaternion.identity;
        Vector3 noseScale = nose != null ? nose.lossyScale : Vector3.one;

        Undo.RecordObject(root, "Player scale");
        root.localScale = Vector3.one;
        Undo.RecordObject(box, "Player collider");
        box.size = Vector3.Scale(box.size, rootScale);
        box.center = Vector3.Scale(box.center, rootScale);
        if (head != null)
        {
            Undo.RecordObject(head, "Head");
            head.position = headPos;
        }

        // pivot ayakta: collider'ın tabanı
        float feetY = box.center.y - box.size.y / 2f;
        GameObject visual = new GameObject("Visual");
        Undo.RegisterCreatedObjectUndo(visual, "Visual");
        visual.layer = root.gameObject.layer;
        visual.transform.SetParent(root, false);
        visual.transform.localPosition = new Vector3(0f, feetY, 0f);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(body.GetComponent<BoxCollider>());   // kökte zaten bir collider var
        Undo.RegisterCreatedObjectUndo(body, "Body");
        body.name = "Body";
        body.layer = root.gameObject.layer;
        body.transform.SetParent(visual.transform, false);
        body.transform.localPosition = new Vector3(box.center.x, box.center.y - feetY, box.center.z);
        body.transform.localScale = rootScale;
        if (rootFilter != null) body.GetComponent<MeshFilter>().sharedMesh = rootFilter.sharedMesh;
        if (rootRenderer != null) body.GetComponent<MeshRenderer>().sharedMaterials = rootRenderer.sharedMaterials;

        if (nose != null)
        {
            Undo.SetTransformParent(nose, visual.transform, "Nose");
            nose.position = nosePos;
            nose.rotation = noseRot;
            nose.localScale = noseScale;
        }

        if (rootRenderer != null) Undo.DestroyObjectImmediate(rootRenderer);
        if (rootFilter != null) Undo.DestroyObjectImmediate(rootFilter);
        return visual.transform;
    }

    private static AnimatorController MakePlayerController(AnimationClip idle, AnimationClip walk,
                                                           AnimationClip carryWalk, AnimationClip jump)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerCtrlPath) != null)
            AssetDatabase.DeleteAsset(PlayerCtrlPath);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(PlayerCtrlPath);
        ctrl.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Carrying", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("M4_Idle", new Vector3(300f, 120f));
        idleState.motion = idle;
        AnimatorState walkState = sm.AddState("M4_Walk", new Vector3(600f, 60f));
        walkState.motion = walk;
        walkState.speed = 2f;   // saniyede iki yalpalama
        AnimatorState carryState = sm.AddState("M4_CarryWalk", new Vector3(600f, 200f));
        carryState.motion = carryWalk;
        carryState.speed = 1.2f;   // yük ağır: daha yavaş adım
        AnimatorState jumpState = sm.AddState("M4_Jump", new Vector3(300f, -20f));
        jumpState.motion = jump;
        jumpState.speed = 3f;   // bütün zıplama ⅓ s
        sm.defaultState = idleState;

        // oyuncu kontrolde: Has Exit Time kapalı, 0.1 s geçiş
        AnimatorStateTransition t = Link(idleState, walkState);
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed");
        t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Carrying");
        t = Link(idleState, carryState);
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed");
        t.AddCondition(AnimatorConditionMode.If, 0f, "Carrying");
        Link(walkState, idleState).AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed");
        Link(carryState, idleState).AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed");
        Link(walkState, carryState).AddCondition(AnimatorConditionMode.If, 0f, "Carrying");
        Link(carryState, walkState).AddCondition(AnimatorConditionMode.IfNot, 0f, "Carrying");

        // Any State → Jump: hemen; Jump → Idle: klip bitince
        AnimatorStateTransition toJump = sm.AddAnyStateTransition(jumpState);
        toJump.hasExitTime = false;
        toJump.duration = 0f;
        toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
        AnimatorStateTransition fromJump = jumpState.AddTransition(idleState);
        fromJump.hasExitTime = true;
        fromJump.exitTime = 0.9f;
        fromJump.duration = 0.1f;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static AnimatorController MakePanelController(AnimationClip show)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PanelCtrlPath) != null)
            AssetDatabase.DeleteAsset(PanelCtrlPath);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(PanelCtrlPath);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState showState = sm.AddState("M4_GameOver_Show", new Vector3(300f, 120f));
        showState.motion = show;
        showState.speed = 2f;   // yarım saniyede belirir
        sm.defaultState = showState;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static AnimatorStateTransition Link(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.1f;
        return t;
    }

    // var olan klibi yeniden kullanır (GUID değişmez), eğrilerini siler
    private static AnimationClip MakeClip(string name, bool loop)
    {
        string path = AnimDir + "/" + name + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(clip))
            AnimationUtility.SetEditorCurve(clip, b, null);

        clip.frameRate = 60f;
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // timeValue: zaman, değer, zaman, değer...
    private static void Key(AnimationClip clip, System.Type type, string property, params float[] timeValue)
    {
        Keyframe[] keys = new Keyframe[timeValue.Length / 2];
        for (int i = 0; i < keys.Length; i++)
            keys[i] = new Keyframe(timeValue[i * 2], timeValue[i * 2 + 1]);

        AnimationCurve curve = new AnimationCurve(keys);
        for (int i = 0; i < keys.Length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", type, property), curve);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
