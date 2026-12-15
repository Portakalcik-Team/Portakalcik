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

// Seviye 9 · Hafta 10: ses ve geri bildirim — blip, zil, patlama, "+3", müzik, bitiş jingle'ı, mixer, kaydırıcılar
// + 5 puanda "Seviye 9 tamamlandı" ekranı, havai fişek ve "Tamam" — iki kez çalışsa da bozmaz
public static class Map9Week10Setup
{
    private const string AudioDir = "Assets/Project/Art/Map9_Audio";
    private const string MixerPath = AudioDir + "/M9_GameMixer.mixer";
    private const string PrefabDir = "Assets/Project/Art/Prefabs/Map9_EC";
    private const string BurstPath = PrefabDir + "/M9_Burst.prefab";
    private const string PopupPath = PrefabDir + "/M9_Popup.prefab";
    private const string PanelCtrlPath = "Assets/Project/Art/Map9_Animations/M9_GameOverPanel.controller";
    private const string ParticleMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";
    private const string OutlineMatPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Outline.mat";

    private static readonly Color Orange = new Color32(0xFF, 0x8C, 0x1A, 255);
    private static readonly Color Gold = new Color32(0xFF, 0xD2, 0x3F, 255);
    private static readonly Color DarkText = new Color32(0x1C, 0x1F, 0x26, 255);

    [MenuItem("Tools/Map9/Hafta 10 Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_9")
        {
            EditorUtility.DisplayDialog("Hafta 10 Kur", "Play modundan çık ve Map_9 sahnesini aç.", "Tamam");
            return;
        }

        // önceki haftaların parçaları
        Map9Carry player = Object.FindAnyObjectByType<Map9Carry>();
        Map9ExitZone exit = Object.FindAnyObjectByType<Map9ExitZone>();
        Map9Round round = Object.FindAnyObjectByType<Map9Round>(FindObjectsInactive.Include);
        Transform canvas = FindRoot(scene, "Canvas");
        Transform gameOverPanel = canvas != null ? canvas.Find("GameOverPanel") : null;
        if (player == null || exit == null || round == null || gameOverPanel == null)
        {
            EditorUtility.DisplayDialog("Hafta 10 Kur",
                "Player, Exit_09, Round_09 ya da Canvas/GameOverPanel bulunamadı.\nÖnce Tools → Map9 → Hafta 7 Kur ve Hafta 9 Kur.", "Tamam");
            return;
        }

        // Adım 2: sesler (Map9_Audio klasöründe — CC0, kaynaklar KAYNAKLAR.txt'de)
        AudioClip pickup = Clip("m9_pickup.ogg");
        AudioClip deliver = Clip("m9_deliver.ogg");
        AudioClip hit = Clip("m9_hit.ogg");
        AudioClip jump = Clip("m9_jump.ogg");
        AudioClip roundOver = Clip("m9_round_over.ogg");
        AudioClip musicLoop = Clip("m9_music_loop.wav");
        AudioClip fanfare = Clip("m9_win_fanfare.wav");
        AudioClip[] pops = { Clip("m9_firework_1.ogg"), Clip("m9_firework_2.ogg"), Clip("m9_firework_3.ogg"), Clip("m9_firework_4.ogg") };
        if (pickup == null || deliver == null || hit == null || jump == null || roundOver == null || musicLoop == null || fanfare == null || pops[0] == null)
        {
            EditorUtility.DisplayDialog("Hafta 10 Kur", "Ses dosyaları eksik: " + AudioDir + " klasörünü kontrol et.", "Tamam");
            return;
        }

        Undo.SetCurrentGroupName("Map9 Hafta 10 Kur");
        int undoGroup = Undo.GetCurrentGroup();

        // Adım 16–18: mixer — Music ve SFX grupları, MusicVolume / SfxVolume dışarı açık
        AudioMixer mixer = MakeMixer(out AudioMixerGroup musicGroup, out AudioMixerGroup sfxGroup);

        // Adım 3–5: oyuncunun hoparlörü — blip, zıplama, darbe (2D, kendi kendine çalmaz)
        Source(player.gameObject, null, false, false, 1f, sfxGroup);
        SetRef(player, "pickupSound", pickup);
        Map9PlayerJump pj = player.GetComponent<Map9PlayerJump>();
        if (pj != null) SetRef(pj, "jumpSound", jump);
        Map9Health health = player.GetComponent<Map9Health>();
        if (health != null) SetRef(health, "hitSound", hit);

        // Adım 6: döngüdeki müzik — Audio_09 objesi
        GameObject audioGo = FindOrMakeRoot(scene, "Audio_09");
        AudioSource music = Source(audioGo, musicLoop, true, true, 0.4f, musicGroup);

        // Adım 7–11: Burst ve Popup prefabları
        ParticleSystem burst = MakeBurstPrefab();
        Map9Popup popup = MakePopupPrefab();

        // Adım 12–13: çıkış kutlar — kendi hoparlörü, zil, patlama, "+N"
        Source(exit.gameObject, null, false, false, 1f, sfxGroup);
        SetRef(exit, "deliverSound", deliver);
        SetRef(exit, "burstPrefab", burst);
        SetRef(exit, "popupPrefab", popup);

        // Adım 15: süre bitince jingle — panel açılınca Play On Awake
        Source(gameOverPanel.gameObject, roundOver, true, false, 1f, sfxGroup);

        // Adım 19: bitiş ekranında iki kaydırıcı
        Slider musicSlider = MakeSlider(gameOverPanel, "MusicSlider", "Müzik", -390f);
        Slider sfxSlider = MakeSlider(gameOverPanel, "SfxSlider", "Efektler", -470f);

        // Adım 20–22: Map9VolumeSettings Audio_09'da, kaydırıcılar ona bağlı
        Map9VolumeSettings vs = audioGo.GetComponent<Map9VolumeSettings>();
        if (vs == null) vs = Undo.AddComponent<Map9VolumeSettings>(audioGo);
        SetRef(vs, "mixer", mixer);
        SetRef(vs, "musicSlider", musicSlider);
        SetRef(vs, "sfxSlider", sfxSlider);
        Wire(musicSlider, vs.SetMusic);
        Wire(sfxSlider, vs.SetSfx);

        // yeni: 5 puanda seviye tamam — tebrik kartı, havai fişek, fanfar, "Tamam"
        Map9LevelComplete win = MakeWinPanel(canvas, fanfare, pops, music, sfxGroup);
        SetRef(round, "levelComplete", win);

        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Hafta 10 kurulumu bitti. Sahneyi Cmd+S ile kaydet, sonra File → Save Project.");
    }

    // ---------- sesler ----------

    private static AudioClip Clip(string file)
    {
        AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/" + file);
        if (c == null) Debug.LogError("Ses bulunamadı: " + AudioDir + "/" + file);
        return c;
    }

    // bir objeye hoparlör: 2D (Spatial Blend 0) — kamera nerede olursa olsun aynı ses
    private static AudioSource Source(GameObject go, AudioClip clip, bool playOnAwake, bool loop, float volume, AudioMixerGroup output)
    {
        AudioSource s = go.GetComponent<AudioSource>();
        if (s == null) s = Undo.AddComponent<AudioSource>(go);
        Undo.RecordObject(s, "Map9 AudioSource");
        s.clip = clip;
        s.playOnAwake = playOnAwake;
        s.loop = loop;
        s.volume = volume;
        s.spatialBlend = 0f;
        if (output != null) s.outputAudioMixerGroup = output;
        EditorUtility.SetDirty(s);
        return s;
    }

    // ---------- Audio Mixer ----------
    // Unity'de mixer'ı koddan kuracak açık bir API yok: Project → Create → Audio Mixer menüsünün
    // kullandığı iç sınıfı (AudioMixerController) çağırıyoruz. Elle yapılan Adım 16–18 ile aynı sonuç.

    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static AudioMixer MakeMixer(out AudioMixerGroup musicGroup, out AudioMixerGroup sfxGroup)
    {
        musicGroup = null;
        sfxGroup = null;

        System.Type ctrlT = FindType("UnityEditor.Audio.AudioMixerController");
        System.Type groupT = FindType("UnityEditor.Audio.AudioMixerGroupController");
        System.Type pathT = FindType("UnityEditor.Audio.AudioGroupParameterPath");
        System.Type exposedT = FindType("UnityEditor.Audio.ExposedAudioParameter");
        System.Type viewT = FindType("UnityEditor.Audio.MixerGroupView");
        if (ctrlT == null || groupT == null || pathT == null || exposedT == null || viewT == null)
        {
            MixerByHand("Unity'nin mixer sınıfları bulunamadı.");
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        }

        try
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null)
            {
                mixer = (AudioMixer)ctrlT.GetMethod("CreateMixerControllerAtPath", All).Invoke(null, new object[] { MixerPath });
                Debug.Log("Mixer oluşturuldu: " + MixerPath);
            }

            object master = ctrlT.GetProperty("masterGroup", All).GetValue(mixer);
            EnsureView(mixer, ctrlT, groupT, viewT, master);
            musicGroup = MixerGroup(mixer, ctrlT, groupT, viewT, master, "Music");
            sfxGroup = MixerGroup(mixer, ctrlT, groupT, viewT, master, "SFX");
            Expose(mixer, ctrlT, groupT, pathT, exposedT, musicGroup, "MusicVolume");
            Expose(mixer, ctrlT, groupT, pathT, exposedT, sfxGroup, "SfxVolume");

            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            return mixer;
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            MixerByHand("Mixer otomatik kurulamadı.");
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        }
    }

    // Audio Mixer penceresinde en az bir "View" olsun — gruplar orada görünür
    private static void EnsureView(AudioMixer mixer, System.Type ctrlT, System.Type groupT, System.Type viewT, object master)
    {
        PropertyInfo viewsP = ctrlT.GetProperty("views", All);
        System.Array views = (System.Array)viewsP.GetValue(mixer);
        if (views != null && views.Length > 0) return;

        object view = System.Activator.CreateInstance(viewT);
        GUID masterId = (GUID)groupT.GetProperty("groupID", All).GetValue(master);
        viewT.GetField("guids", All).SetValue(view, new[] { masterId });
        viewT.GetField("name", All).SetValue(view, "View");
        System.Array arr = System.Array.CreateInstance(viewT, 1);
        arr.SetValue(view, 0);
        viewsP.SetValue(mixer, arr);
        ctrlT.GetProperty("currentViewIndex", All).SetValue(mixer, 0);
    }

    // Master'ın altında bu isimde grup — yoksa oluştur (Groups +)
    private static AudioMixerGroup MixerGroup(AudioMixer mixer, System.Type ctrlT, System.Type groupT, System.Type viewT, object master, string name)
    {
        IEnumerable groups = (IEnumerable)ctrlT.GetMethod("GetAllAudioGroupsSlow", All).Invoke(mixer, null);
        foreach (object g in groups)
            if (((Object)g).name == name) return (AudioMixerGroup)g;

        object group = ctrlT.GetMethod("CreateNewGroup", All).Invoke(mixer, new object[] { name, false });
        ctrlT.GetMethod("AddChildToParent", All).Invoke(mixer, new[] { group, master });

        // pencerede görünsün: şu anki View'a ekle
        GUID id = (GUID)groupT.GetProperty("groupID", All).GetValue(group);
        int index = (int)ctrlT.GetProperty("currentViewIndex", All).GetValue(mixer);
        System.Array views = (System.Array)ctrlT.GetProperty("views", All).GetValue(mixer);
        GUID[] inView = (GUID[])viewT.GetField("guids", All).GetValue(views.GetValue(index));
        if (inView == null || System.Array.IndexOf(inView, id) < 0)
            ctrlT.GetMethod("AddGroupToCurrentView", All).Invoke(mixer, new[] { group });

        Debug.Log("Mixer grubu oluşturuldu: Master/" + name);
        return (AudioMixerGroup)group;
    }

    // grubun Volume'u → sağ tık "Expose to script" → adını değiştir
    private static void Expose(AudioMixer mixer, System.Type ctrlT, System.Type groupT, System.Type pathT, System.Type exposedT, AudioMixerGroup group, string paramName)
    {
        GUID volume = (GUID)groupT.GetMethod("GetGUIDForVolume", All).Invoke(group, null);
        PropertyInfo exposedP = ctrlT.GetProperty("exposedParameters", All);
        FieldInfo guidF = exposedT.GetField("guid", All);
        FieldInfo nameF = exposedT.GetField("name", All);

        System.Array list = (System.Array)exposedP.GetValue(mixer);
        bool has = false;
        foreach (object e in list)
            if ((GUID)guidF.GetValue(e) == volume) has = true;

        if (!has)
        {
            object path = System.Activator.CreateInstance(pathT, All, null, new object[] { group, volume }, null);
            ctrlT.GetMethod("AddExposedParameter", All).Invoke(mixer, new[] { path });
            list = (System.Array)exposedP.GetValue(mixer);
        }

        // isim koddakiyle birebir aynı olmalı: MusicVolume / SfxVolume
        for (int i = 0; i < list.Length; i++)
        {
            object e = list.GetValue(i);
            if ((GUID)guidF.GetValue(e) != volume) continue;
            if ((string)nameF.GetValue(e) == paramName) return;
            nameF.SetValue(e, paramName);
            list.SetValue(e, i);
        }
        exposedP.SetValue(mixer, list);
        MethodInfo changed = ctrlT.GetMethod("OnChangedExposedParameter", All);
        if (changed != null && changed.GetParameters().Length == 0) changed.Invoke(mixer, null);
        Debug.Log("Mixer: " + group.name + " sesi '" + paramName + "' adıyla dışarı açıldı.");
    }

    private static void MixerByHand(string why)
    {
        EditorUtility.DisplayDialog("Hafta 10 Kur",
            why + "\n\nSlayttaki Adım 16–18'i elle yap:\n" +
            "• Window → Audio → Audio Mixer → + → adı M9_GameMixer → " + AudioDir + " klasörüne\n" +
            "• Master altında Music ve SFX grupları\n" +
            "• İkisinin Volume'u → Expose → MusicVolume / SfxVolume\n\nSonra bu menüyü tekrar çalıştır.", "Tamam");
    }

    private static System.Type FindType(string fullName)
    {
        foreach (Assembly a in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            System.Type t = a.GetType(fullName);
            if (t != null) return t;
        }
        return null;
    }

    // ---------- Burst ve Popup prefabları ----------

    // altın-turuncu bir patlama: 30 parçacık bir anda, yerçekimiyle düşer, bitince kendini siler
    private static ParticleSystem MakeBurstPrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath);
        if (existing != null) return existing.GetComponent<ParticleSystem>();   // elle düzenlenmiş prefabı ezme

        GameObject go = new GameObject("M9_Burst");
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // oynarken Duration değişmez

        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = 0.8f;
        main.startSpeed = 3f;         // birinci şahıs: 2.5 m önümüzde — 6 tüm ekranı kaplardı
        main.startSize = 0.12f;
        main.startColor = new ParticleSystem.MinMaxGradient(Orange, Gold);   // portakal turuncusu ↔ altın
        main.gravityModifier = 1f;
        main.playOnAwake = true;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)30) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        // URP: varsayılan parçacık malzemesi pembe görünür — URP'nin kendi ParticlesUnlit'i
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);
        if (mat != null) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        else Debug.LogWarning("URP ParticlesUnlit malzemesi bulunamadı: Burst'e elle bir parçacık malzemesi ver.");

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, BurstPath);
        Object.DestroyImmediate(go);
        Debug.Log("Prefab oluşturuldu: " + BurstPath);
        return prefab.GetComponent<ParticleSystem>();
    }

    // dünyada duran 3D yazı: "+3" — yükselir, solar, kendini siler
    private static Map9Popup MakePopupPrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PopupPath);
        if (existing != null) return existing.GetComponent<Map9Popup>();

        GameObject go = new GameObject("M9_Popup");
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.rectTransform.sizeDelta = new Vector2(4f, 2f);
        tmp.text = "+3";
        tmp.fontSize = 6;                  // ~0.6 m — 2.5 m önümüzde rahat okunur
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Orange;
        Material outline = AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath);
        if (outline != null) tmp.fontSharedMaterial = outline;   // koyu kontur: taşta da gökte de okunur
        go.AddComponent<Map9Popup>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PopupPath);
        Object.DestroyImmediate(go);
        Debug.Log("Prefab oluşturuldu: " + PopupPath);
        return prefab.GetComponent<Map9Popup>();
    }

    // ---------- kaydırıcılar ----------

    private static Slider MakeSlider(Transform panel, string name, string label, float y)
    {
        Transform t = panel.Find(name);
        if (t != null) return t.GetComponent<Slider>();   // elle yapılan ayarları ezme

        DefaultControls.Resources res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd")
        };
        GameObject go = DefaultControls.CreateSlider(res);
        go.name = name;
        SetLayerRecursive(go, LayerMask.NameToLayer("UI"));
        go.transform.SetParent(panel, false);
        Undo.RegisterCreatedObjectUndo(go, "Map9 " + name);

        Place((RectTransform)go.transform, new Vector2(0.5f, 0.5f), new Vector2(100f, y), new Vector2(400f, 20f));
        Slider slider = go.GetComponent<Slider>();
        slider.value = 0.8f;

        // solunda yazısı
        GameObject text = new GameObject("Text (TMP)", typeof(RectTransform));
        text.layer = LayerMask.NameToLayer("UI");
        text.transform.SetParent(go.transform, false);
        Place((RectTransform)text.transform, new Vector2(0.5f, 0.5f), new Vector2(-320f, 0f), new Vector2(220f, 50f));
        ((RectTransform)text.transform).pivot = new Vector2(0.5f, 0.5f);
        TextMeshProUGUI tmp = text.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 36;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.MidlineRight;
        tmp.raycastTarget = false;

        Debug.Log(name + " oluşturuldu.");
        return slider;
    }

    // On Value Changed (Single) → Dynamic float — bir kez
    private static void Wire(Slider slider, UnityEngine.Events.UnityAction<float> call)
    {
        if (slider.onValueChanged.GetPersistentEventCount() > 0) return;
        UnityEventTools.AddPersistentListener(slider.onValueChanged, call);
        EditorUtility.SetDirty(slider);
    }

    // ---------- Seviye tamam ekranı ----------

    private static Map9LevelComplete MakeWinPanel(Transform canvas, AudioClip fanfare, AudioClip[] pops, AudioSource music, AudioMixerGroup sfxGroup)
    {
        GameObject panel = FindOrMakeChild(canvas, "WinPanel", out bool created);
        if (created)
        {
            // tüm ekran, hafif karartma: arkada donmuş labirent, önde fişekler
            RectTransform rt = (RectTransform)panel.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = panel.AddComponent<Image>();
            img.color = new Color32(0, 0, 0, 110);
        }
        panel.transform.SetAsLastSibling();   // her şeyin üstünde

        // havai fişek katmanı — kartın arkasında (önce gelen arkada çizilir)
        GameObject fw = FindOrMakeChild(panel.transform, "Fireworks", out bool fwCreated);
        if (fwCreated)
        {
            RectTransform frt = (RectTransform)fw.transform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            fw.transform.SetAsFirstSibling();
        }
        Source(fw, null, false, false, 1f, sfxGroup);   // patlamaların kendi hoparlörü
        Map9Fireworks fireworks = fw.GetComponent<Map9Fireworks>();
        if (fireworks == null) fireworks = Undo.AddComponent<Map9Fireworks>(fw);
        SetRef(fireworks, "sparkSprite", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"));
        SerializedObject so = new SerializedObject(fireworks);
        SerializedProperty arr = so.FindProperty("popSounds");
        arr.arraySize = pops.Length;
        for (int i = 0; i < pops.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = pops[i];
        so.ApplyModifiedProperties();

        // ortada koyu bir kart: yazı her arka planda okunur
        GameObject card = FindOrMakeChild(panel.transform, "Card", out bool cardCreated);
        TMP_Text scoreText;
        if (cardCreated)
        {
            Place((RectTransform)card.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 620f));
            ((RectTransform)card.transform).pivot = new Vector2(0.5f, 0.5f);
            Image cimg = card.AddComponent<Image>();
            cimg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            cimg.type = Image.Type.Sliced;
            cimg.color = new Color32(0x1C, 0x1F, 0x26, 235);

            Text(card.transform, "TitleText", "TEBRİKLER!", 96, Orange, new Vector2(0f, 190f), new Vector2(1000f, 140f), true);
            Text(card.transform, "MessageText", "Seviye 9'u tamamladınız!\nBir sonraki haritaya geçebilirsiniz.", 50, Color.white,
                new Vector2(0f, 35f), new Vector2(1000f, 170f), false);
            scoreText = Text(card.transform, "ScoreText", "Skor 5   ·   En iyi 5", 38, new Color32(0xB8, 0xC0, 0xCC, 255),
                new Vector2(0f, -95f), new Vector2(1000f, 60f), false);
            Debug.Log("WinPanel oluşturuldu.");
        }
        else
        {
            Transform st = card.transform.Find("ScoreText");
            scoreText = st != null ? st.GetComponent<TMP_Text>() : null;
        }

        // seviye tamam scripti — fanfar Play On Awake: panel açılınca çalar
        Map9LevelComplete win = panel.GetComponent<Map9LevelComplete>();
        if (win == null) win = Undo.AddComponent<Map9LevelComplete>(panel);
        SetRef(win, "scoreText", scoreText);
        SetRef(win, "music", music);
        Source(panel, fanfare, true, false, 1f, sfxGroup);

        // "Tamam" → Map9LevelComplete.Continue (şimdilik Map_9 baştan)
        MakeOkButton(card.transform, win);

        // Hafta 9'daki gibi: belirerek gelsin, zaman dursa da oynasın
        if (panel.GetComponent<CanvasGroup>() == null) Undo.AddComponent<CanvasGroup>(panel);
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PanelCtrlPath);
        if (ctrl != null)
        {
            Animator anim = panel.GetComponent<Animator>();
            if (anim == null) anim = Undo.AddComponent<Animator>(panel);
            Undo.RecordObject(anim, "Map9 WinPanel Animator");
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        panel.SetActive(false);   // 5 puana kadar gizli
        return win;
    }

    private static TMP_Text Text(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 box, bool bold)
    {
        GameObject go = FindOrMakeChild(parent, name, out _);
        Place((RectTransform)go.transform, new Vector2(0.5f, 0.5f), pos, box);
        ((RectTransform)go.transform).pivot = new Vector2(0.5f, 0.5f);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        if (bold) tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void MakeOkButton(Transform card, Map9LevelComplete win)
    {
        GameObject go = FindOrMakeChild(card, "OkButton", out bool created);
        if (created)
        {
            Place((RectTransform)go.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -210f), new Vector2(420f, 100f));
            ((RectTransform)go.transform).pivot = new Vector2(0.5f, 0.5f);
            Image img = go.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = Orange;
            go.AddComponent<Button>();

            GameObject label = FindOrMakeChild(go.transform, "Text (TMP)", out _);
            RectTransform lrt = (RectTransform)label.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = label.AddComponent<TextMeshProUGUI>();
            tmp.text = "Tamam";
            tmp.fontSize = 48;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = DarkText;
            tmp.raycastTarget = false;
        }

        Button button = go.GetComponent<Button>();
        if (button.onClick.GetPersistentEventCount() == 0)
        {
            UnityEventTools.AddPersistentListener(button.onClick, win.Continue);
            EditorUtility.SetDirty(button);
        }
    }

    // ---------- yardımcılar ----------

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root.transform;
        return null;
    }

    private static GameObject FindOrMakeRoot(Scene scene, string name)
    {
        Transform t = FindRoot(scene, name);
        if (t != null) return t.gameObject;
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Map9 " + name);
        Debug.Log(name + " oluşturuldu.");
        return go;
    }

    // child'ı bul (gizli olsa da), yoksa RectTransform'lu yeni obje yap
    private static GameObject FindOrMakeChild(Transform parent, string name, out bool created)
    {
        Transform t = parent.Find(name);
        created = t == null;
        if (!created) return t.gameObject;

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, "Map9 " + name);
        return go;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
    }

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
