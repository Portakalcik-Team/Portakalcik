using System;
using System.Collections;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Map4 · Hafta 10: sesler, teslimde patlama + yükselen "+3", çarpınca "-3", müzik, bitiş jingle'ı,
// Music / SFX gruplu mixer ve bitiş ekranında hatırlayan iki ses slider'ı. İki kez çalışsa da bozmaz.
public static class M4Week10Setup
{
    private const string SoundDir = "Assets/Map4ACM/Audio/W10_Sounds";
    private const string MixerPath = "Assets/Map4ACM/Audio/M4_GameMixer.mixer";
    private const string BurstPath = "Assets/Map4ACM/M4Burst.prefab";
    private const string PopupPath = "Assets/Map4ACM/M4Popup.prefab";

    [MenuItem("Tools/Map4/Hafta 10 Ses ve Geri Bildirim Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_4")
        {
            EditorUtility.DisplayDialog("Hafta 10 Kur", "Play modundan çık ve Map_4 sahnesini aç.", "Tamam");
            return;
        }

        M4PlayerMove player = Object.FindAnyObjectByType<M4PlayerMove>();
        M4FinishZone exit = Object.FindAnyObjectByType<M4FinishZone>();
        M4GameOver gameOver = Object.FindAnyObjectByType<M4GameOver>(FindObjectsInactive.Include);
        if (player == null || exit == null || gameOver == null)
        {
            EditorUtility.DisplayDialog("Hafta 10 Kur", "Sahnede M4PlayerMove, M4FinishZone veya M4GameOver bulunamadı.", "Tamam");
            return;
        }

        AudioClip pickup = Clip("pickup"), deliver = Clip("deliver"), jump = Clip("jump");
        AudioClip hit = Clip("hit"), roundOver = Clip("round_over"), music = Clip("music_loop");
        if (pickup == null || deliver == null || jump == null || hit == null || roundOver == null || music == null)
        {
            EditorUtility.DisplayDialog("Hafta 10 Kur", "Sesler " + SoundDir + " içinde bulunamadı.", "Tamam");
            return;
        }

        Undo.SetCurrentGroupName("Map4 Hafta 10 Kur");
        int undoGroup = Undo.GetCurrentGroup();

        // a. mixer: Master altında Music ve SFX, iki fader script'e açık
        AudioMixer mixer = EnsureMixer();
        AudioMixerGroup musicGroup = FindGroup(mixer, "Music");
        AudioMixerGroup sfxGroup = FindGroup(mixer, "SFX");

        // b. prefablar (varsa dokunma: elle yapılan ayarlar kalsın)
        ParticleSystem burst = EnsureBurst();
        M4Popup popup = EnsurePopup();

        // c. oyuncu: kendi hoparlörü, blip ve zıplama sesi
        EnsureSource(player.gameObject, null, false, false, 1f, sfxGroup);
        SetRef(player.GetComponent<M4PlayerLoad>(), "pickupSound", pickup);
        SetRef(player.GetComponent<M4PlayerJump>(), "jumpSound", jump);

        // d. çıkış: zil, patlama, "+3"
        EnsureSource(exit.gameObject, null, false, false, 1f, sfxGroup);
        SetRef(exit, "deliverSound", deliver);
        SetRef(exit, "burstPrefab", burst);
        SetRef(exit, "popupPrefab", popup);

        // e. tehlikeler: çarpma sesi oyuncunun hoparlöründen, kayıp kırmızı "-3"
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (M4Hazard hazard in root.GetComponentsInChildren<M4Hazard>(true))
            {
                SetRef(hazard, "hitSound", hit);
                SetRef(hazard, "popupPrefab", popup);
            }

        // f. bitiş ekranı açılınca jingle çalar (Play On Awake), timeScale 0 sesi durdurmaz
        EnsureSource(gameOver.gameObject, roundOver, true, false, 1f, sfxGroup);

        // g. müzik: her zaman açık "Audio" nesnesi
        GameObject audioGo = GameObject.Find("Audio");
        if (audioGo == null)
        {
            audioGo = new GameObject("Audio");
            Undo.RegisterCreatedObjectUndo(audioGo, "Audio");
        }
        EnsureSource(audioGo, music, true, true, 0.4f, musicGroup);

        // h. bitiş ekranında iki slider ve onları mixer'a bağlayan script
        Slider musicSlider = EnsureSlider(gameOver.transform, "MusicSlider", "Müzik", -390f);
        Slider sfxSlider = EnsureSlider(gameOver.transform, "SfxSlider", "Efektler", -470f);
        if (mixer != null)
        {
            M4VolumeSettings settings = audioGo.GetComponent<M4VolumeSettings>();
            if (settings == null) settings = Undo.AddComponent<M4VolumeSettings>(audioGo);
            SerializedObject so = new SerializedObject(settings);
            so.FindProperty("mixer").objectReferenceValue = mixer;
            so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
            so.ApplyModifiedProperties();
            Wire(musicSlider, settings.SetMusic);
            Wire(sfxSlider, settings.SetSfx);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = audioGo;
        Debug.Log(mixer != null
            ? "Map4 Hafta 10: sesler, mixer, prefablar ve slider'lar kuruldu. Ctrl+S ile sahneyi kaydet."
            : "Map4 Hafta 10: mixer kurulamadı (yukarıdaki hataya bak). Diğer her şey kuruldu; mixer'ı elle yapıp menüyü tekrar çalıştır.");
    }

    private static AudioClip Clip(string name)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(SoundDir + "/" + name + ".wav");
    }

    // Play On Awake kapalı = sadece script çalar; Spatial Blend 0 = 2D, kamera uzakta olsa da tam ses
    private static AudioSource EnsureSource(GameObject go, AudioClip clip, bool playOnAwake, bool loop,
                                            float volume, AudioMixerGroup output)
    {
        AudioSource src = go.GetComponent<AudioSource>();
        if (src == null) src = Undo.AddComponent<AudioSource>(go);
        Undo.RecordObject(src, "Audio Source");
        src.clip = clip;
        src.playOnAwake = playOnAwake;
        src.loop = loop;
        src.volume = volume;
        src.spatialBlend = 0f;
        if (output != null) src.outputAudioMixerGroup = output;
        return src;
    }

    private static void SetRef(Object target, string field, Object value)
    {
        if (target == null) return;
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    // slayttaki Burst: 1 s, hız 4 (gözün 3 m önünde, 6 yüzümüze çarpıyordu), boy 0.3, altın, yerçekimi 1
    private static ParticleSystem EnsureBurst()
    {
        ParticleSystem existing = AssetDatabase.LoadAssetAtPath<ParticleSystem>(BurstPath);
        if (existing != null) return existing;

        GameObject go = new GameObject("M4Burst");
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = 0.8f;
        main.startSpeed = 4f;
        main.startSize = 0.3f;
        ColorUtility.TryParseHtmlString("#FFD23F", out Color gold);
        main.startColor = gold;
        main.gravityModifier = 1f;
        main.playOnAwake = true;
        main.stopAction = ParticleSystemStopAction.Destroy;   // son parçacık ölünce kendini siler

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });   // 30 tane, hepsi bir anda

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        // URP'de varsayılan yumuşak nokta
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        if (mat == null) mat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, BurstPath);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<ParticleSystem>();
    }

    // dünyada duran 3D yazı (Canvas'ta değil): kalın, ortalı, portakal rengi
    private static M4Popup EnsurePopup()
    {
        M4Popup existing = AssetDatabase.LoadAssetAtPath<M4Popup>(PopupPath);
        if (existing != null) return existing;

        GameObject go = new GameObject("M4Popup");
        TextMeshPro text = go.AddComponent<TextMeshPro>();
        if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
        text.text = "+3";
        text.fontSize = 8f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        ColorUtility.TryParseHtmlString("#FF8C1A", out Color orange);
        text.color = orange;
        text.rectTransform.sizeDelta = new Vector2(4f, 2f);
        go.AddComponent<M4Popup>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PopupPath);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<M4Popup>();
    }

    // slayttaki gibi: Pos 100,y · 400 geniş · solunda sağa yaslı beyaz yazı
    private static Slider EnsureSlider(Transform panel, string name, string label, float y)
    {
        Transform existing = panel.Find(name);
        if (existing != null) return existing.GetComponent<Slider>();

        DefaultControls.Resources res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
        };
        GameObject go = DefaultControls.CreateSlider(res);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(panel, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(100f, y);
        rt.sizeDelta = new Vector2(400f, 30f);
        Slider slider = go.GetComponent<Slider>();
        slider.value = 0.8f;

        GameObject textGo = new GameObject("Text (TMP)", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        TextMeshProUGUI text = textGo.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
        text.text = label;
        text.fontSize = 36f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Right;
        RectTransform trt = text.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
        trt.anchoredPosition = new Vector2(-320f, 0f);
        trt.sizeDelta = new Vector2(220f, 50f);

        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = panel.gameObject.layer;
        return slider;
    }

    // On Value Changed → Dynamic float: slider kendi değerini verir
    private static void Wire(Slider slider, UnityEngine.Events.UnityAction<float> call)
    {
        Undo.RecordObject(slider, "Slider");
        for (int i = slider.onValueChanged.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(slider.onValueChanged, i);
        UnityEventTools.AddPersistentListener(slider.onValueChanged, call);
        EditorUtility.SetDirty(slider);
    }

    internal static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
    {
        if (mixer == null) return null;
        foreach (AudioMixerGroup g in mixer.FindMatchingGroups(string.Empty))
            if (g.name == name) return g;

        // yeni yapılmış mixer'da yukarıdaki liste boş gelebilir: editörün kendi listesine bak
        MethodInfo all = mixer.GetType().GetMethod("GetAllAudioGroupsSlow",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (all == null) return null;
        foreach (AudioMixerGroup g in (IEnumerable)all.Invoke(mixer, null))
            if (g.name == name) return g;
        return null;
    }

    // ---- mixer ----
    // Unity mixer oluşturmak için public API vermiyor; Window → Audio Mixer'ın kullandığı
    // AudioMixerController'ı reflection ile çağırıyoruz. Başarısız olursa slayt 16-18'i elle yap.
    private static AudioMixer EnsureMixer()
    {
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        try
        {
            Assembly editor = typeof(Editor).Assembly;
            Type ctrlType = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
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
            Debug.LogError("Map4 Hafta 10: mixer otomatik kurulamadı (" + e.GetBaseException().Message + "). " +
                           "Slayt 16-18'i elle yap: " + MixerPath + ", Master altında Music ve SFX, " +
                           "Volume'leri MusicVolume / SfxVolume adıyla expose et; sonra menüyü tekrar çalıştır.");
            return mixer != null && FindGroup(mixer, "Music") != null ? mixer : null;
        }
    }

    // Audio Mixer penceresi sadece View'daki grupları gösterir; yoksa bütün gruplarla bir "View" kur
    private static void EnsureView(AudioMixer mixer, Type ctrlType)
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

    private static void EnsureGroup(AudioMixer mixer, Type ctrlType, object master, string name, string exposedName)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        AudioMixerGroup group = FindGroup(mixer, name);
        if (group == null)
        {
            group = (AudioMixerGroup)ctrlType.GetMethod("CreateNewGroup", any).Invoke(mixer, new object[] { name, false });
            ctrlType.GetMethod("AddChildToParent", any).Invoke(mixer, new object[] { group, master });
            // yeni mixer'da hiç View yok: o durumda EnsureView hepsini ekler
            Array views = (Array)ctrlType.GetProperty("views", any).GetValue(mixer);
            if (views.Length > 0) ctrlType.GetMethod("AddGroupToCurrentView", any).Invoke(mixer, new object[] { group });
        }

        PropertyInfo exposedProp = ctrlType.GetProperty("exposedParameters", any);
        foreach (object p in (IEnumerable)exposedProp.GetValue(mixer))
            if ((string)p.GetType().GetField("name", any).GetValue(p) == exposedName) return;

        // grubun Volume'ünü expose et ve adını koy
        Assembly editor = ctrlType.Assembly;
        object guid = group.GetType().GetMethod("GetGUIDForVolume", any).Invoke(group, null);
        Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
        object path = Activator.CreateInstance(pathType, any, null, new object[] { group, guid }, null);
        ctrlType.GetMethod("AddExposedParameter", any).Invoke(mixer, new[] { path });

        Array arr = (Array)exposedProp.GetValue(mixer);
        for (int i = 0; i < arr.Length; i++)
        {
            object p = arr.GetValue(i);
            FieldInfo guidField = p.GetType().GetField("guid", any);
            if (!guidField.GetValue(p).Equals(guid)) continue;
            p.GetType().GetField("name", any).SetValue(p, exposedName);
            arr.SetValue(p, i);
        }
        exposedProp.SetValue(mixer, arr);
        MethodInfo changed = ctrlType.GetMethod("OnChangedExposedParameter", any);
        if (changed != null && changed.GetParameters().Length == 0) changed.Invoke(mixer, null);
    }
}
