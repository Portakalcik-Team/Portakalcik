using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Seviye 9 · Hafta 9: oyuncu animasyonları (nefes, yürüyüş, taşıma, zıplama) ve bitiş ekranının belirmesi — iki kez çalışsa da bozmaz
public static class Map9Week9Setup
{
    private const string AnimDir = "Assets/Project/Art/Map9_Animations";

    private const string IdlePath = AnimDir + "/M9_Idle.anim";
    private const string WalkPath = AnimDir + "/M9_Walk.anim";
    private const string CarryWalkPath = AnimDir + "/M9_Walk_Tasima.anim";
    private const string JumpPath = AnimDir + "/M9_Jump.anim";
    private const string ShowPath = AnimDir + "/M9_GameOver_Show.anim";

    private const string PlayerCtrlPath = AnimDir + "/M9_Player.controller";
    private const string PanelCtrlPath = AnimDir + "/M9_GameOverPanel.controller";

    [MenuItem("Tools/Map9/Hafta 9 Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_9")
        {
            EditorUtility.DisplayDialog("Hafta 9 Kur", "Play modundan çık ve Map_9 sahnesini aç.", "Tamam");
            return;
        }

        // oyuncu: kökte fizik, Visual'de görünüş (Hafta 3'ten beri böyle)
        Map9PlayerJump jump = Object.FindAnyObjectByType<Map9PlayerJump>();
        Transform visual = jump != null ? jump.transform.Find("Visual") : null;
        if (visual == null)
        {
            EditorUtility.DisplayDialog("Hafta 9 Kur", "Player ya da Player/Visual bulunamadı.", "Tamam");
            return;
        }

        // bitiş paneli Hafta 7'de kuruldu
        Transform panel = FindGameOverPanel(scene);
        if (panel == null)
        {
            EditorUtility.DisplayDialog("Hafta 9 Kur", "Canvas/GameOverPanel yok. Önce Tools → Map9 → Hafta 7 Kur.", "Tamam");
            return;
        }

        Undo.SetCurrentGroupName("Map9 Hafta 9 Kur");
        int undoGroup = Undo.GetCurrentGroup();

        // Adım 4: klasör
        if (!AssetDatabase.IsValidFolder(AnimDir))
        {
            AssetDatabase.CreateFolder("Assets/Project/Art", "Map9_Animations");
            Debug.Log("Klasör: " + AnimDir);
        }

        // Adım 4–6, 14, 18: klipler
        AnimationClip idle = MakeClip(IdlePath, true, FillIdle);
        AnimationClip walk = MakeClip(WalkPath, true, FillWalk);
        AnimationClip carryWalk = MakeClip(CarryWalkPath, true, FillCarryWalk);
        AnimationClip jumpClip = MakeClip(JumpPath, false, FillJump);
        AnimationClip show = MakeClip(ShowPath, false, FillShow);

        // Adım 8–9, 15: oyuncunun durum makinesi
        AnimatorController playerCtrl = MakePlayerController(idle, walk, carryWalk, jumpClip);
        AnimatorController panelCtrl = MakePanelController(show);

        // Adım 12: Visual'e Animator, Player'a Map9PlayerAnimator
        Animator visualAnim = visual.GetComponent<Animator>();
        if (visualAnim == null) visualAnim = Undo.AddComponent<Animator>(visual.gameObject);
        Undo.RecordObject(visualAnim, "Map9 Visual Animator");
        visualAnim.runtimeAnimatorController = playerCtrl;
        visualAnim.applyRootMotion = false;                          // klipler oyuncuyu asla yürütmesin
        visualAnim.updateMode = AnimatorUpdateMode.Normal;           // tur bitince gövde de donsun
        visualAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;  // kamera kafanın içinde: ekranda olmasa da oynasın (gölgesi görünür)

        Map9PlayerAnimator pa = jump.GetComponent<Map9PlayerAnimator>();
        if (pa == null) pa = Undo.AddComponent<Map9PlayerAnimator>(jump.gameObject);
        SetRef(pa, "animator", visualAnim);

        // Adım 18 + 20: panel Canvas Group ile belirir, Unscaled Time ile zaman dursa da oynar
        if (panel.GetComponent<CanvasGroup>() == null) Undo.AddComponent<CanvasGroup>(panel.gameObject);
        Animator panelAnim = panel.GetComponent<Animator>();
        if (panelAnim == null) panelAnim = Undo.AddComponent<Animator>(panel.gameObject);
        Undo.RecordObject(panelAnim, "Map9 Panel Animator");
        panelAnim.runtimeAnimatorController = panelCtrl;
        panelAnim.applyRootMotion = false;
        panelAnim.updateMode = AnimatorUpdateMode.UnscaledTime;

        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Hafta 9 kurulumu bitti. Sahneyi Ctrl+S ile kaydet.");
    }

    // ---------- klipler ----------

    // 60 kare/sn: 0:30 = yarım saniye (derste olduğu gibi)
    private static AnimationClip MakeClip(string path, bool loop, System.Action<AnimationClip> fill)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null) return clip;   // elle düzenlenmiş klibi ezme

        clip = new AnimationClip { frameRate = 60f };
        fill(clip);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        Debug.Log("Klip oluşturuldu: " + path);
        return clip;
    }

    // Idle: 0:30'da Y 1.05 — nefes alır
    private static void FillIdle(AnimationClip c)
    {
        Scale(c, "", new[] { 0f, 0.5f, 1f }, new[] { 1f, 1f, 1f }, new[] { 1f, 1.05f, 1f }, new[] { 1f, 1f, 1f });
    }

    // Walk: ayaktan sağa-sola yalpalar, kollar ve bacaklar sallanır (state Speed 2 → saniyede iki adım)
    private static void FillWalk(AnimationClip c)
    {
        WalkCycle(c, 6f, 25f, 20f, 1f);
    }

    // Taşıma: daha ağır — daha çok yalpalar, kollar az sallanır, gövde biraz basık
    private static void FillCarryWalk(AnimationClip c)
    {
        WalkCycle(c, 10f, 8f, 14f, 0.95f);
    }

    private static void WalkCycle(AnimationClip c, float lean, float arm, float leg, float squashY)
    {
        float[] t = { 0f, 0.25f, 0.5f, 0.75f, 1f };
        Euler(c, "", 2, t, new[] { 0f, lean, 0f, -lean, 0f });            // Z: yalpalama
        Euler(c, "Kol_L", 0, t, new[] { 0f, arm, 0f, -arm, 0f });          // X: kollar karşılıklı
        Euler(c, "Kol_R", 0, t, new[] { 0f, -arm, 0f, arm, 0f });
        Euler(c, "Bacak_L", 0, t, new[] { 0f, -leg, 0f, leg, 0f });        // bacaklar kolların tersine
        Euler(c, "Bacak_R", 0, t, new[] { 0f, leg, 0f, -leg, 0f });
        if (squashY != 1f)
        {
            float[] k = { 0f, 1f };
            Scale(c, "", k, new[] { 1f, 1f }, new[] { squashY, squashY }, new[] { 1f, 1f });
        }
    }

    // Jump: 0:00 esner, 0:20 basılır, 1:00 oturur (state Speed 3 → hepsi ⅓ sn)
    private static void FillJump(AnimationClip c)
    {
        float[] t = { 0f, 20f / 60f, 1f };
        Scale(c, "", t, new[] { 0.8f, 1.15f, 1f }, new[] { 1.25f, 0.85f, 1f }, new[] { 0.8f, 1.15f, 1f });
    }

    // Bitiş ekranı: görünmez ve küçükten → tam ve normal boya
    private static void FillShow(AnimationClip c)
    {
        float[] t = { 0f, 1f };
        Curve(c, "", typeof(CanvasGroup), "m_Alpha", t, new[] { 0f, 1f });
        Curve(c, "", typeof(RectTransform), "m_LocalScale.x", t, new[] { 0.8f, 1f });
        Curve(c, "", typeof(RectTransform), "m_LocalScale.y", t, new[] { 0.8f, 1f });
        Curve(c, "", typeof(RectTransform), "m_LocalScale.z", t, new[] { 0.8f, 1f });
    }

    private static void Scale(AnimationClip c, string path, float[] t, float[] x, float[] y, float[] z)
    {
        Curve(c, path, typeof(Transform), "m_LocalScale.x", t, x);
        Curve(c, path, typeof(Transform), "m_LocalScale.y", t, y);
        Curve(c, path, typeof(Transform), "m_LocalScale.z", t, z);
    }

    // açı: Animation penceresinin kaydettiği gibi üç eksen birden (axis'teki değişir, diğerleri 0)
    private static void Euler(AnimationClip c, string path, int axis, float[] t, float[] v)
    {
        float[] zero = new float[t.Length];
        string[] names = { "localEulerAnglesRaw.x", "localEulerAnglesRaw.y", "localEulerAnglesRaw.z" };
        for (int i = 0; i < 3; i++)
            Curve(c, path, typeof(Transform), names[i], t, i == axis ? v : zero);
    }

    private static void Curve(AnimationClip c, string path, System.Type type, string prop, float[] t, float[] v)
    {
        Keyframe[] keys = new Keyframe[t.Length];
        for (int i = 0; i < t.Length; i++) keys[i] = new Keyframe(t[i], v[i]);   // düz teğet: uçlarda yavaş, ortada hızlı
        AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, type, prop), new AnimationCurve(keys));
    }

    // ---------- Animator Controller'lar ----------

    private static AnimatorController MakePlayerController(AnimationClip idle, AnimationClip walk, AnimationClip carryWalk, AnimationClip jumpClip)
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerCtrlPath);
        if (ctrl != null) return ctrl;   // elle düzenlenmiş controller'ı ezme

        ctrl = AnimatorController.CreateAnimatorControllerAtPath(PlayerCtrlPath);
        ctrl.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Carrying", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState sIdle = State(sm, "M9_Idle", idle, 1f, new Vector3(300f, 120f));
        AnimatorState sWalk = State(sm, "M9_Walk", walk, 2f, new Vector3(600f, 60f));               // saniyede iki adım
        AnimatorState sCarry = State(sm, "M9_Walk_Tasima", carryWalk, 1.4f, new Vector3(600f, 200f)); // ağır: daha yavaş
        AnimatorState sJump = State(sm, "M9_Jump", jumpClip, 3f, new Vector3(300f, -40f));          // ⅓ sn
        sm.defaultState = sIdle;

        // oyuncu kontrolde: Has Exit Time kapalı, 0.1 sn geçiş — 0.5 eşiği fizikteki minik hızlarda titremeyi önler
        AnimatorStateTransition t;
        t = Go(sIdle, sWalk); t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed"); t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Carrying");
        t = Go(sIdle, sCarry); t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed"); t.AddCondition(AnimatorConditionMode.If, 0f, "Carrying");
        t = Go(sWalk, sIdle); t.AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed");
        t = Go(sCarry, sIdle); t.AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed");
        t = Go(sWalk, sCarry); t.AddCondition(AnimatorConditionMode.If, 0f, "Carrying");
        t = Go(sCarry, sWalk); t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Carrying");

        // Any State → Jump: tetik gelince hemen
        AnimatorStateTransition toJump = sm.AddAnyStateTransition(sJump);
        toJump.hasExitTime = false;
        toJump.hasFixedDuration = true;
        toJump.duration = 0f;
        toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        // Jump → Idle: zıplama sonuna kadar oynasın (Has Exit Time açık)
        AnimatorStateTransition back = sJump.AddTransition(sIdle);
        back.hasExitTime = true;
        back.exitTime = 0.9f;
        back.hasFixedDuration = true;
        back.duration = 0.1f;

        EditorUtility.SetDirty(ctrl);
        Debug.Log("Animator Controller oluşturuldu: " + PlayerCtrlPath);
        return ctrl;
    }

    private static AnimatorController MakePanelController(AnimationClip show)
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(PanelCtrlPath);
        if (ctrl != null) return ctrl;

        ctrl = AnimatorController.CreateAnimatorControllerAtPath(PanelCtrlPath);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        sm.defaultState = State(sm, "M9_GameOver_Show", show, 2f, new Vector3(300f, 120f));   // yarım saniyede belirir

        EditorUtility.SetDirty(ctrl);
        Debug.Log("Animator Controller oluşturuldu: " + PanelCtrlPath);
        return ctrl;
    }

    private static AnimatorState State(AnimatorStateMachine sm, string name, AnimationClip clip, float speed, Vector3 pos)
    {
        AnimatorState s = sm.AddState(name, pos);
        s.motion = clip;
        s.speed = speed;
        s.writeDefaultValues = true;   // klibin dokunmadığı açı/boy sahnedeki haline dönsün
        return s;
    }

    private static AnimatorStateTransition Go(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.1f;
        return t;
    }

    // ---------- yardımcılar ----------

    private static Transform FindGameOverPanel(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "Canvas") continue;
            Transform p = root.transform.Find("GameOverPanel");   // gizli olsa da bulur
            if (p != null) return p;
        }
        return null;
    }

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
