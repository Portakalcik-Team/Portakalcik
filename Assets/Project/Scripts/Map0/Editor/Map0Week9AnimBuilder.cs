using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// 9. hafta: slayttaki Visual (ayakta pivot), Idle/Walk/Jump klipleri, Animator,
// taşırken ağır yürüyüş ve Unscaled Time ile beliren oyun sonu ekranını Map_0'a uygular
public static class Map0Week9AnimBuilder
{
    const string ScenePath = "Assets/Scenes/Map_0.unity";
    const string Folder = "Assets/Project/Art/Map0_Animations";
    const string PlayerName = "Map0_Week1_Oyuncu";
    const string HudName = "Map0_Week7_HUD";
    const float Fps = 60f;

    [MenuItem("Map0/Hafta 9 Animasyonu Kur")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Map_0")
        {
            EditorUtility.DisplayDialog("Map0", "Önce Assets/Scenes/Map_0.unity sahnesini aç.", "Tamam");
            return;
        }
        if (!BuildInScene()) return;
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Map0 Hafta 9 kuruldu: Visual, 4 oyuncu klibi, Animator, oyun sonu belirmesi. Sahneyi kaydet (Ctrl+S).");
    }

    // komut satırından: -executeMethod Map0Week9AnimBuilder.BuildBatch
    public static void BuildBatch()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (!BuildInScene()) { EditorApplication.Exit(1); return; }
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Map0 Hafta 9 batch: kuruldu ve kaydedildi.");
    }

    static bool BuildInScene()
    {
        GameObject player = FindRoot(PlayerName);
        GameObject hud = FindRoot(HudName);
        if (player == null || hud == null)
        {
            Debug.LogError("Map0 Hafta 9: oyuncu ya da Hafta 7 HUD bulunamadı (önce Hafta 7'yi kur).");
            return false;
        }
        Transform panelT = hud.transform.Find("GameOverPanel");
        if (panelT == null) { Debug.LogError("Map0 Hafta 9: GameOverPanel bulunamadı."); return false; }

        EnsureFolder();

        // ---------- 1) Klipler ----------
        AnimationClip idle = Clip("Map0_Courier_Idle", true, c =>
        {
            // nefes: 1 s'de bir hafifçe uzar (0:30'da 1.05)
            Scale(c, "", new[] { 0f, 30f, 60f },
                new[] { 1f, 0.985f, 1f }, new[] { 1f, 1.05f, 1f }, new[] { 1f, 0.985f, 1f });
        });

        AnimationClip walk = Clip("Map0_Courier_Walk", true, c =>
        {
            // ayaktan ayağa sallanma: ±6° yan yatma, iki adımda bir küçük zıplama
            Euler(c, "", 0, new[] { 0f, 60f }, new[] { 0f, 0f });
            Euler(c, "", 1, new[] { 0f, 60f }, new[] { 0f, 0f });
            Euler(c, "", 2, new[] { 0f, 15f, 30f, 45f, 60f }, new[] { 0f, 6f, 0f, -6f, 0f });
            Scale(c, "", new[] { 0f, 15f, 30f, 45f, 60f },
                new[] { 1f, 1f, 1f, 1f, 1f }, new[] { 1f, 0.97f, 1.03f, 0.97f, 1f }, new[] { 1f, 1f, 1f, 1f, 1f });
        });

        AnimationClip carryWalk = Clip("Map0_Courier_CarryWalk", true, c =>
        {
            // yük altında: daha basık, öne eğik, ağır ve geniş sallanma
            Euler(c, "", 0, new[] { 0f, 60f }, new[] { 8f, 8f });
            Euler(c, "", 1, new[] { 0f, 60f }, new[] { 0f, 0f });
            Euler(c, "", 2, new[] { 0f, 15f, 30f, 45f, 60f }, new[] { 0f, 9f, 0f, -9f, 0f });
            Scale(c, "", new[] { 0f, 15f, 30f, 45f, 60f },
                new[] { 1.06f, 1.09f, 1.06f, 1.09f, 1.06f }, new[] { 0.94f, 0.9f, 0.94f, 0.9f, 0.94f }, new[] { 1.06f, 1.09f, 1.06f, 1.09f, 1.06f });
        });

        AnimationClip jump = Clip("Map0_Courier_Jump", false, c =>
        {
            // 0:00 uzama (0.8 × 1.25), 0:20 basılma (1.15 × 0.85), 1:00 dinlen
            Scale(c, "", new[] { 0f, 20f, 60f },
                new[] { 0.8f, 1.15f, 1f }, new[] { 1.25f, 0.85f, 1f }, new[] { 0.8f, 1.15f, 1f });
        });

        AnimationClip show = Clip("Map0_GameOver_Show", false, c =>
        {
            // panel kararır, kart 0.8'den büyüyüp hafif taşar, sonra oturur
            var alpha = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));
            AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(CanvasGroup), "m_Alpha"), alpha);
            float[] t = { 0f, 40f, 60f };
            float[] s = { 0.8f, 1.04f, 1f };
            Scale(c, "Kart", t, s, s, s);
        });

        // ---------- 2) Oyuncu Animator Controller ----------
        string courierPath = Folder + "/Map0_Courier.controller";
        AssetDatabase.DeleteAsset(courierPath);
        AnimatorController courier = AnimatorController.CreateAnimatorControllerAtPath(courierPath);
        courier.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        courier.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        courier.AddParameter("Carrying", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = courier.layers[0].stateMachine;
        AnimatorState sIdle = sm.AddState("Courier_Idle", new Vector3(300, 120));
        AnimatorState sWalk = sm.AddState("Courier_Walk", new Vector3(600, 120));
        AnimatorState sCarry = sm.AddState("Courier_CarryWalk", new Vector3(600, 240));
        AnimatorState sJump = sm.AddState("Courier_Jump", new Vector3(300, 0));
        sIdle.motion = idle; sWalk.motion = walk; sCarry.motion = carryWalk; sJump.motion = jump;
        sWalk.speed = 2f;     // saniyede iki adım
        sCarry.speed = 1.4f;  // yük altında daha ağır
        sJump.speed = 3f;     // bütün zıplama ⅓ s
        sm.defaultState = sIdle;

        // oyuncu kontroldeyken: Has Exit Time kapalı, 0.1 s geçiş
        Quick(sIdle, sWalk, t => { t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed"); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Carrying"); });
        Quick(sIdle, sCarry, t => { t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "MoveSpeed"); t.AddCondition(AnimatorConditionMode.If, 0, "Carrying"); });
        Quick(sWalk, sIdle, t => t.AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed"));
        Quick(sCarry, sIdle, t => t.AddCondition(AnimatorConditionMode.Less, 0.5f, "MoveSpeed"));
        Quick(sWalk, sCarry, t => t.AddCondition(AnimatorConditionMode.If, 0, "Carrying"));
        Quick(sCarry, sWalk, t => t.AddCondition(AnimatorConditionMode.IfNot, 0, "Carrying"));

        // Any State → Jump: anında; Jump → Idle: klip bitince
        AnimatorStateTransition toJump = sm.AddAnyStateTransition(sJump);
        toJump.hasExitTime = false;
        toJump.duration = 0f;
        toJump.canTransitionToSelf = false;
        toJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
        AnimatorStateTransition back = sJump.AddTransition(sIdle);
        back.hasExitTime = true;
        back.exitTime = 1f;
        back.duration = 0.05f;

        // ---------- 3) Oyun sonu Animator Controller ----------
        string panelCtrlPath = Folder + "/Map0_GameOverPanel.controller";
        AssetDatabase.DeleteAsset(panelCtrlPath);
        AnimatorController panelCtrl = AnimatorController.CreateAnimatorControllerAtPath(panelCtrlPath);
        AnimatorState sShow = panelCtrl.layers[0].stateMachine.AddState("GameOver_Show", new Vector3(300, 120));
        sShow.motion = show;
        sShow.speed = 2f; // 0.5 s'de belirir
        panelCtrl.layers[0].stateMachine.defaultState = sShow;

        // ---------- 4) Sahne: Root + Visual (ayakta pivot) ----------
        Transform root = player.transform;
        Transform oldVisual = root.Find("Visual");
        Transform nose = root.Find("Map0_Week4_Burun");
        if (oldVisual != null)
        {
            // tekrar çalıştırma: burnu köke geri al, eski Visual'ı sil
            Transform n = oldVisual.Find("Map0_Week4_Burun");
            if (n != null) { n.SetParent(root, true); nose = n; }
            Undo.DestroyObjectImmediate(oldVisual.gameObject);
        }

        Material bodyMat = null;
        MeshRenderer rootMr = player.GetComponent<MeshRenderer>();
        if (rootMr != null) bodyMat = rootMr.sharedMaterial;

        GameObject visual = new GameObject("Visual");
        Undo.RegisterCreatedObjectUndo(visual, "Map0 Hafta 9");
        visual.transform.SetParent(root, false);
        visual.transform.localPosition = new Vector3(0f, -1f, 0f); // ayaklar: ortanın 1 m altı
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(visual.transform, false);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);
        Object.DestroyImmediate(body.GetComponent<Collider>()); // kökte zaten var
        if (bodyMat != null) body.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

        if (nose != null) nose.SetParent(visual.transform, true); // 0, 1.7, 0.5

        // kökün kendi görüntüsü artık Body'de
        if (rootMr != null) Object.DestroyImmediate(rootMr);
        MeshFilter rootMf = player.GetComponent<MeshFilter>();
        if (rootMf != null) Object.DestroyImmediate(rootMf);

        Animator anim = visual.AddComponent<Animator>();
        anim.runtimeAnimatorController = courier;
        anim.applyRootMotion = false; // klipler kuryeyi asla taşımasın
        anim.updateMode = AnimatorUpdateMode.Normal;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        Map0PlayerAnimator pa = player.GetComponent<Map0PlayerAnimator>();
        if (pa == null) pa = player.AddComponent<Map0PlayerAnimator>();
        SerializedObject so = new SerializedObject(pa);
        so.FindProperty("animator").objectReferenceValue = anim;
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---------- 5) Oyun sonu paneli: Canvas Group + Unscaled Time ----------
        GameObject panel = panelT.gameObject;
        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
        Animator panelAnim = panel.GetComponent<Animator>();
        if (panelAnim == null) panelAnim = panel.AddComponent<Animator>();
        panelAnim.runtimeAnimatorController = panelCtrl;
        panelAnim.applyRootMotion = false;
        panelAnim.updateMode = AnimatorUpdateMode.UnscaledTime; // timeScale 0'da da oynar
        panel.SetActive(false);

        // ---------- 6) Tur süresi 90 kalsın ----------
        Map0Round round = Object.FindAnyObjectByType<Map0Round>(FindObjectsInactive.Include);
        if (round != null)
        {
            SerializedObject rso = new SerializedObject(round);
            rso.FindProperty("roundLength").floatValue = 90f;
            rso.ApplyModifiedPropertiesWithoutUndo();
        }

        AssetDatabase.SaveAssets();
        return true;
    }

    // ---------- Yardımcılar ----------

    static AnimationClip Clip(string name, bool loop, System.Action<AnimationClip> fill)
    {
        string path = Folder + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AnimationClip c = new AnimationClip { frameRate = Fps };
        fill(c);
        AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(c);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(c, s);
        AssetDatabase.CreateAsset(c, path);
        return c;
    }

    static void Scale(AnimationClip c, string path, float[] frames, float[] x, float[] y, float[] z)
    {
        Set(c, path, typeof(Transform), "m_LocalScale.x", frames, x);
        Set(c, path, typeof(Transform), "m_LocalScale.y", frames, y);
        Set(c, path, typeof(Transform), "m_LocalScale.z", frames, z);
    }

    static void Euler(AnimationClip c, string path, int axis, float[] frames, float[] values)
    {
        string a = axis == 0 ? "x" : axis == 1 ? "y" : "z";
        Set(c, path, typeof(Transform), "localEulerAnglesRaw." + a, frames, values);
    }

    static void Set(AnimationClip c, string path, System.Type type, string prop, float[] frames, float[] values)
    {
        var keys = new Keyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++) keys[i] = new Keyframe(frames[i] / Fps, values[i]);
        var curve = new AnimationCurve(keys);
        for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f); // uçlarda yavaş, ortada hızlı
        AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, type, prop), curve);
    }

    static void Quick(AnimatorState from, AnimatorState to, System.Action<AnimatorStateTransition> conditions)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.1f;
        conditions(t);
    }

    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Project/Art", "Map0_Animations");
    }

    static GameObject FindRoot(string name)
    {
        foreach (GameObject r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (r.name == name) return r;
        return null;
    }
}
