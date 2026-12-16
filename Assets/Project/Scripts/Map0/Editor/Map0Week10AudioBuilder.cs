using System;
using System.Collections;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// 10. hafta: slayttaki ses ve geri bildirim adımlarını Map_0'a uygular:
// oyuncuya hoparlör (alma/zıplama/çarpma), döngülü müzik, teslimde çan + parçacık + "+N",
// oyun sonu müziği, Music/SFX gruplu mixer ve bitiş ekranında hatırlayan iki ses kaydırıcısı
public static class Map0Week10AudioBuilder
{
    const string ScenePath = "Assets/Scenes/Map_0.unity";
    const string SoundDir = "Assets/Project/Audio/Map0/W10_Sounds";
    const string MixerPath = "Assets/Project/Audio/Map0/Map0_GameMixer.mixer";
    const string PrefabDir = "Assets/Project/Art/Prefabs/Map0";
    const string BurstPath = PrefabDir + "/Map0_Burst.prefab";
    const string PopupPath = PrefabDir + "/Map0_Popup.prefab";
    const string HazardPrefabPath = PrefabDir + "/Map0_Tehlike.prefab";
    const string ParticleMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";
    const string PlayerName = "Map0_Week1_Oyuncu";
    const string HudName = "Map0_Week7_HUD";
    const string AudioName = "Map0_Week10_Audio";

    // Hafta 7 kartıyla aynı renkler
    static readonly Color CardBg = new Color(0.11f, 0.095f, 0.085f, 0.93f);
    static readonly Color TextMain = new Color(1f, 0.96f, 0.9f);
    static readonly Color TextDim = new Color(1f, 0.96f, 0.9f, 0.7f);
    static readonly Color Orange = new Color(1f, 0.62f, 0.11f);
    static readonly Color Track = new Color(1f, 0.96f, 0.9f, 0.14f);
    static readonly Color Gold = new Color(1f, 0.824f, 0.247f);   // FFD23F
    static readonly Color Ink = new Color(0.11f, 0.12f, 0.15f);    // 1C1F26

    [MenuItem("Map0/Hafta 10 Ses ve Geri Bildirimi Kur")]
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
        Debug.Log("Map0 Hafta 10 kuruldu: sesler, müzik, teslim kutlaması, mixer ve ses kaydırıcıları. Sahneyi kaydet (Ctrl+S).");
    }

    // komut satırından: -executeMethod Map0Week10AudioBuilder.BuildBatch
    public static void BuildBatch()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (!BuildInScene()) { EditorApplication.Exit(1); return; }
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Map0 Hafta 10 batch: kuruldu ve kaydedildi.");
    }

    static bool BuildInScene()
    {
        GameObject player = FindRoot(PlayerName);
        GameObject hud = FindRoot(HudName);
        if (player == null || hud == null)
        {
            Debug.LogError("Map0 Hafta 10: oyuncu ya da Hafta 7 HUD bulunamadı.");
            return false;
        }
        Transform panelT = hud.transform.Find("GameOverPanel");
        RectTransform card = panelT != null ? panelT.Find("Kart") as RectTransform : null;
        if (card == null) { Debug.LogError("Map0 Hafta 10: GameOverPanel/Kart bulunamadı."); return false; }

        // ---------- 1) Sesler ----------
        AudioClip pickup = Clip("pickup"), deliver = Clip("deliver"), jump = Clip("jump");
        AudioClip hit = Clip("hit"), roundOver = Clip("round_over"), music = Clip("music_loop");
        if (pickup == null || deliver == null || music == null || roundOver == null)
        {
            Debug.LogError("Map0 Hafta 10: sesler " + SoundDir + " altında bulunamadı.");
            return false;
        }

        // ---------- 2) Mixer: Master altında Music ve SFX ----------
        AudioMixer mixer = EnsureMixer();
        if (mixer == null) return false;
        AudioMixerGroup musicGroup = FindGroup(mixer, "Music");
        AudioMixerGroup sfxGroup = FindGroup(mixer, "SFX");

        // ---------- 3) Oyuncunun hoparlörü: 2D, kendiliğinden çalmaz ----------
        AudioSource voice = Speaker(player, sfxGroup);
        SetObject(player.GetComponent<Map0PlayerCarry>(), "pickupSound", pickup);
        Map0PlayerJump pj = player.GetComponent<Map0PlayerJump>();
        if (pj != null) SetObject(pj, "jumpSound", jump);

        // ---------- 4) Tehlikeler: çarpınca oyuncunun hoparlörü "hit" çalar ----------
        GameObject hazardPrefab = PrefabUtility.LoadPrefabContents(HazardPrefabPath);
        foreach (Map0Hazard h in hazardPrefab.GetComponentsInChildren<Map0Hazard>(true)) SetObject(h, "hitSound", hit);
        PrefabUtility.SaveAsPrefabAsset(hazardPrefab, HazardPrefabPath);
        PrefabUtility.UnloadPrefabContents(hazardPrefab);
        foreach (Map0Hazard h in Object.FindObjectsByType<Map0Hazard>(FindObjectsInactive.Include)) SetObject(h, "hitSound", hit);

        // ---------- 5) Burst ve Popup prefabları ----------
        ParticleSystem burst = BuildBurst();
        Map0Popup popup = BuildPopup();

        // ---------- 6) Teslim bölgeleri kutlar ----------
        int zones = 0;
        foreach (Map0DeliveryZone zone in Object.FindObjectsByType<Map0DeliveryZone>(FindObjectsInactive.Include))
        {
            Speaker(zone.gameObject, sfxGroup);
            SetObject(zone, "deliverSound", deliver);
            SetObject(zone, "burstPrefab", burst);
            SetObject(zone, "popupPrefab", popup);
            zones++;
        }

        // ---------- 7) Müzik: döngülü, hep açık Audio nesnesi ----------
        GameObject old = FindRoot(AudioName);
        if (old != null) Object.DestroyImmediate(old);
        GameObject audioGo = new GameObject(AudioName);
        AudioSource musicSrc = audioGo.AddComponent<AudioSource>();
        musicSrc.clip = music;
        musicSrc.playOnAwake = true;
        musicSrc.loop = true;
        musicSrc.volume = 0.4f;
        musicSrc.spatialBlend = 0f;
        musicSrc.outputAudioMixerGroup = musicGroup;

        // ---------- 8) Oyun sonu müziği: panel açılınca bir kez çalar ----------
        GameObject panel = panelT.gameObject;
        AudioSource jingle = panel.GetComponent<AudioSource>();
        if (jingle == null) jingle = panel.AddComponent<AudioSource>();
        jingle.clip = roundOver;
        jingle.playOnAwake = true;
        jingle.loop = false;
        jingle.spatialBlend = 0f;
        jingle.outputAudioMixerGroup = sfxGroup;

        // ---------- 9) Bitiş kartı: kaydırıcılara yer aç ----------
        Slider musicSlider, sfxSlider;
        BuildSliders(card, out musicSlider, out sfxSlider);

        // ---------- 10) VolumeSettings + kaydırıcı bağlantıları (Dynamic float) ----------
        Map0VolumeSettings vs = audioGo.AddComponent<Map0VolumeSettings>();
        SetObject(vs, "mixer", mixer);
        SetObject(vs, "musicSlider", musicSlider);
        SetObject(vs, "sfxSlider", sfxSlider);
        UnityEventTools.AddPersistentListener(musicSlider.onValueChanged, vs.SetMusic);
        UnityEventTools.AddPersistentListener(sfxSlider.onValueChanged, vs.SetSfx);

        Debug.Log("Map0 Hafta 10: " + zones + " teslim bölgesi kutlamaya bağlandı.");
        return true;
    }

    // ---------- Prefablar ----------

    // 30 parçacıklık tek seferlik portakal-altın patlama; son parçacık ölünce kendini siler
    static ParticleSystem BuildBurst()
    {
        GameObject go = new GameObject("Map0_Burst");
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 6.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.35f);
        // altın ile portakal arası: her parçacık biraz farklı
        main.startColor = new ParticleSystem.MinMaxGradient(Gold, Orange);
        main.gravityModifier = 1f;
        main.playOnAwake = true;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        // sonlara doğru küçülüp kaybolsun: patlama "pof" diye bitsin, kesilmesin
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0f)));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);
        if (mat == null) mat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        r.sharedMaterial = mat;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, BurstPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<ParticleSystem>();
    }

    // dünyada duran, kameraya dönen "+N" yazısı: yükselir, solar, kendini siler
    static Map0Popup BuildPopup()
    {
        GameObject go = new GameObject("Map0_Popup");
        TextMeshPro t = go.AddComponent<TextMeshPro>();
        t.font = TMP_Settings.defaultFontAsset;
        t.text = "+3";
        t.fontSize = 10f; // yaklaşık 1 m boy
        t.fontStyle = FontStyles.Bold;
        t.color = Ink;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(4f, 2f);
        Map0Popup p = go.AddComponent<Map0Popup>();
        SerializedObject so = new SerializedObject(p);
        so.FindProperty("riseSpeed").floatValue = 1.5f;
        so.FindProperty("lifetime").floatValue = 1f;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, PopupPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<Map0Popup>();
    }

    // ---------- Bitiş kartı ve kaydırıcılar ----------

    static void BuildSliders(RectTransform card, out Slider musicSlider, out Slider sfxSlider)
    {
        // önceki kurulumdan kalanları sil, menü tekrar çalışabilsin
        foreach (string n in new[] { "SesAyirici", "MusicSlider", "SfxSlider" })
        {
            Transform t = card.Find(n);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        // kart uzar; yazı ve düğme yukarı kayar, altta ses bölümü açılır
        card.sizeDelta = new Vector2(760, 740);
        RectTransform result = card.Find("ResultText") as RectTransform;
        if (result != null) result.anchoredPosition = new Vector2(0, 150);
        RectTransform button = card.Find("PlayAgainButton") as RectTransform;
        if (button != null) button.anchoredPosition = new Vector2(0, -60);

        // ince ayırıcı çizgi
        RectTransform sep = Rect("SesAyirici", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        sep.anchoredPosition = new Vector2(0, -150);
        sep.sizeDelta = new Vector2(600, 2);
        Image sepImg = sep.gameObject.AddComponent<Image>();
        sepImg.color = Track;
        sepImg.raycastTarget = false;

        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        musicSlider = Slider("MusicSlider", card, new Vector2(70, -210), "Müzik", rounded, knob, font);
        sfxSlider = Slider("SfxSlider", card, new Vector2(70, -280), "Efektler", rounded, knob, font);
    }

    static Slider Slider(string name, RectTransform parent, Vector2 pos, string label, Sprite rounded, Sprite knob, TMP_FontAsset font)
    {
        RectTransform root = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        root.anchoredPosition = pos;
        root.sizeDelta = new Vector2(400, 36);

        // iz: krem, çok soluk
        RectTransform bg = Rect("Background", root, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f));
        bg.sizeDelta = new Vector2(0, 10);
        Image bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = rounded; bgImg.type = Image.Type.Sliced; bgImg.color = Track;
        bgImg.pixelsPerUnitMultiplier = 3f;

        // dolu kısım: portakal
        RectTransform fillArea = Rect("Fill Area", root, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f));
        fillArea.sizeDelta = new Vector2(-20, 10);
        RectTransform fill = Rect("Fill", fillArea, Vector2.zero, new Vector2(0, 1), new Vector2(0.5f, 0.5f));
        fill.sizeDelta = new Vector2(10, 0);
        Image fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.sprite = rounded; fillImg.type = Image.Type.Sliced; fillImg.color = Orange;
        fillImg.pixelsPerUnitMultiplier = 3f;
        fillImg.raycastTarget = false;

        // tutamaç: krem yuvarlak
        RectTransform handleArea = Rect("Handle Slide Area", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        handleArea.sizeDelta = new Vector2(-20, 0);
        RectTransform handle = Rect("Handle", handleArea, Vector2.zero, new Vector2(0, 1), new Vector2(0.5f, 0.5f));
        handle.sizeDelta = new Vector2(30, 0);
        Image handleImg = handle.gameObject.AddComponent<Image>();
        handleImg.sprite = knob; handleImg.color = TextMain;

        Slider s = root.gameObject.AddComponent<Slider>();
        s.fillRect = fill;
        s.handleRect = handle;
        s.targetGraphic = handleImg;
        s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f;
        s.value = 0.8f;
        ColorBlock c = s.colors;
        c.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        c.highlightedColor = Color.white;
        c.pressedColor = Orange;
        c.selectedColor = Color.white;
        c.fadeDuration = 0.08f;
        s.colors = c;
        Navigation nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav;

        // etiket: kaydırıcının solunda, sağa yaslı
        RectTransform lr = Rect("Text (TMP)", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(1, 0.5f));
        lr.anchoredPosition = new Vector2(-24, 0);
        lr.sizeDelta = new Vector2(200, 50);
        TextMeshProUGUI t = lr.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = 34;
        t.fontStyle = FontStyles.Bold;
        t.color = TextDim;
        t.text = label;
        t.alignment = TextAlignmentOptions.MidlineRight;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return s;
    }

    // ---------- Mixer (reflection: Unity'nin mixer oluşturma API'si editörde gizli) ----------

    static AudioMixer EnsureMixer()
    {
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        try
        {
            Type ctrlType = typeof(Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController", true);
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            if (mixer == null)
                mixer = (AudioMixer)ctrlType.GetMethod("CreateMixerControllerAtPath", any).Invoke(null, new object[] { MixerPath });

            object master = ctrlType.GetProperty("masterGroup", any).GetValue(mixer);
            EnsureGroup(mixer, ctrlType, master, "Music", "MusicVolume");
            EnsureGroup(mixer, ctrlType, master, "SFX", "SfxVolume");
            EnsureView(mixer, ctrlType);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            return mixer;
        }
        catch (Exception e)
        {
            Debug.LogError("Map0 Hafta 10: mixer otomatik kurulamadı (" + e.GetBaseException().Message + "). " +
                           "Slayt 16-18'i elle yap: " + MixerPath + ", Master altında Music ve SFX, Volume'leri MusicVolume / SfxVolume adıyla expose et.");
            return mixer != null && FindGroup(mixer, "Music") != null ? mixer : null;
        }
    }

    static void EnsureView(AudioMixer mixer, Type ctrlType)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        PropertyInfo viewsProp = ctrlType.GetProperty("views", any);
        Array views = (Array)viewsProp.GetValue(mixer);
        if (views.Length > 0) return;

        ArrayList guids = new ArrayList();
        Type guidType = null;
        foreach (object g in (IEnumerable)ctrlType.GetMethod("GetAllAudioGroupsSlow", any).Invoke(mixer, null))
        {
            object id = g.GetType().GetProperty("groupID", any).GetValue(g);
            guidType = id.GetType();
            guids.Add(id);
        }
        Type viewType = ctrlType.Assembly.GetType("UnityEditor.Audio.MixerGroupView", true);
        object view = Activator.CreateInstance(viewType);
        viewType.GetField("name", any).SetValue(view, "View");
        viewType.GetField("guids", any).SetValue(view, guids.ToArray(guidType));
        Array newViews = Array.CreateInstance(viewType, 1);
        newViews.SetValue(view, 0);
        viewsProp.SetValue(mixer, newViews);
    }

    static void EnsureGroup(AudioMixer mixer, Type ctrlType, object master, string name, string exposedName)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        AudioMixerGroup group = FindGroup(mixer, name);
        if (group == null)
        {
            group = (AudioMixerGroup)ctrlType.GetMethod("CreateNewGroup", any).Invoke(mixer, new object[] { name, false });
            ctrlType.GetMethod("AddChildToParent", any).Invoke(mixer, new object[] { group, master });
            Array views = (Array)ctrlType.GetProperty("views", any).GetValue(mixer);
            if (views.Length > 0) ctrlType.GetMethod("AddGroupToCurrentView", any).Invoke(mixer, new object[] { group });
        }

        PropertyInfo exposedProp = ctrlType.GetProperty("exposedParameters", any);
        foreach (object p in (IEnumerable)exposedProp.GetValue(mixer))
            if ((string)p.GetType().GetField("name", any).GetValue(p) == exposedName) return;

        object guid = group.GetType().GetMethod("GetGUIDForVolume", any).Invoke(group, null);
        Type pathType = ctrlType.Assembly.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
        object path = Activator.CreateInstance(pathType, any, null, new object[] { group, guid }, null);
        ctrlType.GetMethod("AddExposedParameter", any).Invoke(mixer, new[] { path });

        Array arr = (Array)exposedProp.GetValue(mixer);
        for (int i = 0; i < arr.Length; i++)
        {
            object p = arr.GetValue(i);
            if (!p.GetType().GetField("guid", any).GetValue(p).Equals(guid)) continue;
            p.GetType().GetField("name", any).SetValue(p, exposedName);
            arr.SetValue(p, i);
        }
        exposedProp.SetValue(mixer, arr);
        MethodInfo changed = ctrlType.GetMethod("OnChangedExposedParameter", any);
        if (changed != null && changed.GetParameters().Length == 0) changed.Invoke(mixer, null);
    }

    static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
    {
        foreach (AudioMixerGroup g in mixer.FindMatchingGroups(""))
            if (g.name == name) return g;
        return null;
    }

    // ---------- Yardımcılar ----------

    static AudioClip Clip(string name)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(SoundDir + "/" + name + ".wav");
    }

    // 2D hoparlör: kendiliğinden çalmaz, SFX grubuna gider
    static AudioSource Speaker(GameObject go, AudioMixerGroup group)
    {
        AudioSource s = go.GetComponent<AudioSource>();
        if (s == null) s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = false;
        s.spatialBlend = 0f;
        s.outputAudioMixerGroup = group;
        return s;
    }

    static RectTransform Rect(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    static void SetObject(Object target, string field, Object value)
    {
        if (target == null) return;
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Map0 Hafta 10: " + target.GetType().Name + "." + field + " yok."); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject FindRoot(string name)
    {
        foreach (GameObject r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (r.name == name) return r;
        return null;
    }
}
