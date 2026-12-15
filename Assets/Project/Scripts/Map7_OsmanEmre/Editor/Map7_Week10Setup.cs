#if UNITY_EDITOR
using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Map 7 · Hafta 10 + Karanlık Atmosfer & Dr. Doom Kurulumu:
// - Map7_GameMixer.mixer (Music & SFX grupları, MusicVolume & SfxVolume exposed parametreleri)
// - Map7_Burst.prefab (Altın parçacık patlaması) ve Map7_Popup.prefab (3D yükselen "+1"/"+3" yazısı)
// - Player_Prefab: Dr. Doom görünümü + 2D SFX AudioSource
// - Map_7 sahnesi: Map7_Audio (Map7_AudioManager, Map7_VolumeSettings, Map7_DarkAtmosphere, 10 ses klibi)
// - GameOverPanel: SFX AudioSource + Müzik ve Efektler sliderları (PlayerPrefs ile hatırlayan)
public static class Map7_Week10Setup
{
    private const string AudioDir = "Assets/Project/Audio";
    private const string SoundsDir = "Assets/Project/Audio/Map7_Sounds";
    private const string PrefabDir = "Assets/Project/Art/Prefabs/Map7_OsmanEmre";
    private const string AnimDir = "Assets/Project/Art/Map7_Animations";

    private const string MixerPath = AudioDir + "/Map7_GameMixer.mixer";
    private const string BurstPrefabPath = PrefabDir + "/Map7_Burst.prefab";
    private const string PopupPrefabPath = PrefabDir + "/Map7_Popup.prefab";
    private const string PlayerPrefabPath = PrefabDir + "/Player_Prefab.prefab";

    [MenuItem("Tools/Map7/Hafta 10 Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Map_7")
        {
            EditorUtility.DisplayDialog("Map7 Hafta 10 Kur", "Play modundan çık ve Map_7 sahnesini aç.", "Tamam");
            return;
        }

        EnsureFolder("Assets/Project", "Audio");
        EnsureFolder(AudioDir, "Map7_Sounds");
        EnsureFolder("Assets/Project", "Art");
        EnsureFolder("Assets/Project/Art", "Prefabs");
        EnsureFolder("Assets/Project/Art/Prefabs", "Map7_OsmanEmre");

        // Yeni kopyalanan Map7_*.mp3 dosyalarını Unity veritabanına tanıt
        AssetDatabase.Refresh();

        // Önceki haftaların HUD (W07) veya Animasyon (W09) kurulumları eksikse otomatik tamamla
        if (UnityEngine.Object.FindFirstObjectByType<Map7_GameOver>(FindObjectsInactive.Include) == null ||
            AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/Map7_Player.controller") == null)
        {
            Map7_Week9Setup.Run();
        }

        // 1) AudioMixer oluştur / yükle (Music & SFX grupları + MusicVolume & SfxVolume parametreleri)
        AudioMixer mixer = CreateOrUpdateMixer(MixerPath, out AudioMixerGroup musicGroup, out AudioMixerGroup sfxGroup);

        // 2) Kutlama Prefab'ları: Map7_Burst.prefab ve Map7_Popup.prefab
        ParticleSystem burstPrefab = BuildBurstPrefab(BurstPrefabPath);
        Map7_Popup popupPrefab = BuildPopupPrefab(PopupPrefabPath);

        // 3) Player_Prefab: Dr. Doom modelini fırınla + W09 Animator'ı koru + 2D SFX AudioSource ekle
        AnimatorController playerCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/Map7_Player.controller");
        SetupPlayerPrefab(playerCtrl, sfxGroup);
        SetupScenePlayerIfPresent(playerCtrl, sfxGroup);

        // 4) Sahnede Map7_Audio objesi: döngü müzik, 10 ses klibi, kutlama prefab'ları ve karanlık atmosfer
        GameObject audioObj = SetupSceneAudioObject(
            musicGroup, sfxGroup, burstPrefab, popupPrefab,
            out Map7_VolumeSettings volumeSettings);

        // 5) GameOverPanel: SFX AudioSource + Müzik / Efektler sliderları + Map7_VolumeSettings bağlantısı
        SetupGameOverPanelSlidersAndSpeaker(sfxGroup, mixer, volumeSettings);

        // 6) Karanlık atmosferi (soğuk ay ışığı ve gece sisi) sahneye şimdiden uygula
        Map7_DarkAtmosphere dark = audioObj.GetComponent<Map7_DarkAtmosphere>();
        if (dark != null) dark.ApplyAtmosphere();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Map7] Hafta 10 + Karanlık Atmosfer + Dr. Doom kurulumu tamamlandı! Sahneyi Ctrl+S ile kaydet.");
    }

    // ---------- 1. AudioMixer (Map7_GameMixer.mixer) ----------

    static AudioMixer CreateOrUpdateMixer(string path, out AudioMixerGroup musicGroup, out AudioMixerGroup sfxGroup)
    {
        musicGroup = null;
        sfxGroup = null;

        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
        try
        {
            Type ctrlType = FindEditorType("UnityEditor.Audio.AudioMixerController");
            Type grpType = FindEditorType("UnityEditor.Audio.AudioMixerGroupController");
            Type eapType = FindEditorType("UnityEditor.Audio.ExposedAudioParameter");

            if (mixer == null && ctrlType != null)
            {
                MethodInfo createAtPath = ctrlType.GetMethod(
                    "CreateMixerControllerAtPath",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (createAtPath != null)
                {
                    mixer = createAtPath.Invoke(null, new object[] { path }) as AudioMixer;
                }
            }

            if (mixer != null && ctrlType != null && grpType != null)
            {
                object master = ctrlType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(mixer);

                object musicCtrl = FindOrAddGroup(mixer, ctrlType, master, "Music");
                object sfxCtrl = FindOrAddGroup(mixer, ctrlType, master, "SFX");

                if (eapType != null)
                {
                    ExposeGroupVolume(mixer, ctrlType, grpType, eapType, musicCtrl, "MusicVolume");
                    ExposeGroupVolume(mixer, ctrlType, grpType, eapType, sfxCtrl, "SfxVolume");
                }

                EditorUtility.SetDirty(mixer);
                AssetDatabase.SaveAssets();
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Map7] AudioMixer otomatik kurulum uyarısı (yedek ses kontrolü devrede): " + ex.Message);
        }

        if (mixer == null)
            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);

        if (mixer != null)
        {
            AudioMixerGroup[] mg = mixer.FindMatchingGroups("Music");
            if (mg != null && mg.Length > 0) musicGroup = mg[0];

            AudioMixerGroup[] sg = mixer.FindMatchingGroups("SFX");
            if (sg != null && sg.Length > 0) sfxGroup = sg[0];
        }

        return mixer;
    }

    static object FindOrAddGroup(AudioMixer mixer, Type ctrlType, object masterGroup, string groupName)
    {
        AudioMixerGroup[] existing = mixer.FindMatchingGroups(groupName);
        if (existing != null)
        {
            foreach (AudioMixerGroup g in existing)
                if (g != null && g.name == groupName) return g;
        }

        if (masterGroup == null) return null;

        object newGroup = null;
        foreach (MethodInfo m in ctrlType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (m.Name != "CreateNewGroup") continue;
            ParameterInfo[] ps = m.GetParameters();
            if (ps.Length == 2 && ps[0].ParameterType == typeof(string) && ps[1].ParameterType == typeof(bool))
            {
                newGroup = m.Invoke(mixer, new object[] { groupName, false });
                break;
            }
            if (ps.Length == 1 && ps[0].ParameterType == typeof(string))
            {
                newGroup = m.Invoke(mixer, new object[] { groupName });
                break;
            }
        }

        if (newGroup != null)
        {
            foreach (MethodInfo m in ctrlType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (m.Name == "AddChildToParent" && m.GetParameters().Length == 2)
                {
                    m.Invoke(mixer, new[] { newGroup, masterGroup });
                    break;
                }
            }
        }

        return newGroup;
    }

    static void ExposeGroupVolume(AudioMixer mixer, Type ctrlType, Type grpType, Type eapType, object groupCtrl, string exposedName)
    {
        if (groupCtrl == null) return;

        MethodInfo getGuid = grpType.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (getGuid == null) return;
        object guidVal = getGuid.Invoke(groupCtrl, null);
        if (guidVal == null) return;

        PropertyInfo expProp = ctrlType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (expProp != null)
        {
            Array current = expProp.GetValue(mixer) as Array;
            if (current != null)
            {
                FieldInfo nameFieldCheck = eapType.GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (object item in current)
                {
                    string existingName = nameFieldCheck?.GetValue(item) as string;
                    if (existingName == exposedName) return; // Zaten expose edilmiş
                }
            }
        }

        object param = Activator.CreateInstance(eapType);
        eapType.GetField("guid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(param, guidVal);
        eapType.GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(param, exposedName);

        MethodInfo addExp = ctrlType.GetMethod("AddExposedParameter", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (addExp != null)
        {
            addExp.Invoke(mixer, new[] { param });
        }
        else if (expProp != null)
        {
            Array oldArr = expProp.GetValue(mixer) as Array;
            int len = oldArr != null ? oldArr.Length : 0;
            Array newArr = Array.CreateInstance(eapType, len + 1);
            if (oldArr != null) Array.Copy(oldArr, newArr, len);
            newArr.SetValue(param, len);
            expProp.SetValue(mixer, newArr);
        }
    }

    static Type FindEditorType(string fullName)
    {
        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType(fullName, false);
            if (t != null) return t;
        }
        return null;
    }

    // ---------- 2. Kutlama Prefab'ları (Map7_Burst & Map7_Popup) ----------

    // Slayt 25-26: 30 altın nokta patlaması, tek seferlik, Stop Action = Destroy
    static ParticleSystem BuildBurstPrefab(string path)
    {
        GameObject temp = new GameObject("Map7_Burst");
        try
        {
            ParticleSystem ps = temp.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.startLifetime = 0.8f;
            main.startSpeed = 6f;
            main.startSize = 0.3f;
            main.startColor = (Color)new Color32(0xFF, 0xD2, 0x3F, 0xFF); // #FFD23F altın sarısı
            main.gravityModifier = 1f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;

            ParticleSystemRenderer psr = temp.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Material mat = GraphicsSettings.currentRenderPipeline != null
                    ? GraphicsSettings.currentRenderPipeline.defaultParticleMaterial
                    : null;
                if (mat == null)
                    mat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
                if (mat != null) psr.sharedMaterial = mat;
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
            return saved != null ? saved.GetComponent<ParticleSystem>() : null;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(temp);
        }
    }

    // Slayt 29-31: 3D TextMeshPro yükselen "+3" / "+1" yazısı
    static Map7_Popup BuildPopupPrefab(string path)
    {
        GameObject temp = new GameObject("Map7_Popup");
        try
        {
            TextMeshPro tmp = temp.AddComponent<TextMeshPro>();
            tmp.text = "+3";
            tmp.fontSize = 9f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.84f, 0.15f);
            tmp.rectTransform.sizeDelta = new Vector2(5f, 2f);

            Map7_Popup popup = temp.AddComponent<Map7_Popup>();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
            return saved != null ? saved.GetComponent<Map7_Popup>() : popup;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(temp);
        }
    }

    // ---------- 3. Player_Prefab (Dr. Doom + 2D SFX AudioSource) ----------

    static void SetupPlayerPrefab(AnimatorController playerCtrl, AudioMixerGroup sfxGroup)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null)
        {
            Debug.LogError("[Map7] Player_Prefab bulunamadı: " + PlayerPrefabPath);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            WirePlayerDoomAndSpeaker(root, playerCtrl, sfxGroup);
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void SetupScenePlayerIfPresent(AnimatorController playerCtrl, AudioMixerGroup sfxGroup)
    {
        foreach (Map7_PlayerLook pl in UnityEngine.Object.FindObjectsByType<Map7_PlayerLook>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            WirePlayerDoomAndSpeaker(pl.gameObject, playerCtrl, sfxGroup);
            EditorUtility.SetDirty(pl.gameObject);
        }
    }

    static void WirePlayerDoomAndSpeaker(GameObject root, AnimatorController playerCtrl, AudioMixerGroup sfxGroup)
    {
        // Dr. Doom modelini ayak pivotlu Visual altında yeniden kur
        Map7_PlayerLook look = root.GetComponent<Map7_PlayerLook>();
        if (look == null) look = root.AddComponent<Map7_PlayerLook>();
        look.Build();

        // W09 Animator bağlantısını Visual üzerinde koru
        Transform vis = root.transform.Find("Visual");
        if (vis != null && playerCtrl != null)
        {
            Animator anim = vis.GetComponent<Animator>();
            if (anim == null) anim = vis.gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = playerCtrl;
            anim.applyRootMotion = false;
            anim.updateMode = AnimatorUpdateMode.Normal;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Map7_PlayerAnimator pa = root.GetComponent<Map7_PlayerAnimator>();
            if (pa == null) pa = root.AddComponent<Map7_PlayerAnimator>();
            SetRef(pa, "animator", anim);
        }

        // Slayt 15: Oyuncunun kendi SFX hoparlörü (Play On Awake kapalı, 2D spatialBlend = 0, Output = SFX)
        AudioSource sfx = root.GetComponent<AudioSource>();
        if (sfx == null) sfx = root.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.loop = false;
        sfx.spatialBlend = 0f;
        if (sfxGroup != null) sfx.outputAudioMixerGroup = sfxGroup;
    }

    // ---------- 4. Sahnedeki Map7_Audio Objesi ----------

    static GameObject SetupSceneAudioObject(
        AudioMixerGroup musicGroup,
        AudioMixerGroup sfxGroup,
        ParticleSystem burstPrefab,
        Map7_Popup popupPrefab,
        out Map7_VolumeSettings volumeSettings)
    {
        Map7_AudioManager existingMgr = UnityEngine.Object.FindFirstObjectByType<Map7_AudioManager>(FindObjectsInactive.Include);
        GameObject go = existingMgr != null ? existingMgr.gameObject : GameObject.Find("Map7_Audio");
        if (go == null)
        {
            go = new GameObject("Map7_Audio");
            Undo.RegisterCreatedObjectUndo(go, "Map7_Audio");
        }

        AudioClip musicLoop   = LoadClip("Map7_music_loop.mp3");
        AudioClip pickupClip  = LoadClip("Map7_pickup.mp3");
        AudioClip jumpClip    = LoadClip("Map7_jump.mp3");
        AudioClip hitClip     = LoadClip("Map7_hit.mp3");
        AudioClip throwClip   = LoadClip("Map7_throw.mp3");
        AudioClip splatClip   = LoadClip("Map7_splat.mp3");
        AudioClip gameOver1   = LoadClip("Map7_game_over1.mp3");
        AudioClip gameOver2   = LoadClip("Map7_game_over2.mp3");
        AudioClip levelComp1  = LoadClip("Map7_level_complete1.mp3");
        AudioClip levelComp2  = LoadClip("Map7_level_complete2.mp3");

        // Slayt 22: Music objesi (Play On Awake açık, Loop açık, Volume 0.4, 2D)
        AudioSource musicSrc = go.GetComponent<AudioSource>();
        if (musicSrc == null) musicSrc = Undo.AddComponent<AudioSource>(go);
        musicSrc.clip = musicLoop;
        musicSrc.playOnAwake = true;
        musicSrc.loop = true;
        musicSrc.volume = 0.4f;
        musicSrc.spatialBlend = 0f;
        if (musicGroup != null) musicSrc.outputAudioMixerGroup = musicGroup;

        Map7_AudioManager mgr = go.GetComponent<Map7_AudioManager>();
        if (mgr == null) mgr = Undo.AddComponent<Map7_AudioManager>(go);

        SerializedObject so = new SerializedObject(mgr);
        so.FindProperty("musicGroup").objectReferenceValue = musicGroup;
        so.FindProperty("sfxGroup").objectReferenceValue = sfxGroup;
        so.FindProperty("musicLoop").objectReferenceValue = musicLoop;
        so.FindProperty("baseMusicVolume").floatValue = 0.4f;
        so.FindProperty("pickupSound").objectReferenceValue = pickupClip;
        so.FindProperty("jumpSound").objectReferenceValue = jumpClip;
        so.FindProperty("hitSound").objectReferenceValue = hitClip;
        so.FindProperty("throwSound").objectReferenceValue = throwClip;
        so.FindProperty("splatSound").objectReferenceValue = splatClip;
        so.FindProperty("gameOverSound1").objectReferenceValue = gameOver1;
        so.FindProperty("gameOverSound2").objectReferenceValue = gameOver2;
        so.FindProperty("levelCompleteSound1").objectReferenceValue = levelComp1;
        so.FindProperty("levelCompleteSound2").objectReferenceValue = levelComp2;
        so.FindProperty("burstPrefab").objectReferenceValue = burstPrefab;
        so.FindProperty("popupPrefab").objectReferenceValue = popupPrefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        volumeSettings = go.GetComponent<Map7_VolumeSettings>();
        if (volumeSettings == null) volumeSettings = Undo.AddComponent<Map7_VolumeSettings>(go);

        if (go.GetComponent<Map7_DarkAtmosphere>() == null)
            Undo.AddComponent<Map7_DarkAtmosphere>(go);

        EditorUtility.SetDirty(go);
        return go;
    }

    // ---------- 5. GameOverPanel Hoparlörü + Müzik & Efektler Sliderları ----------

    static void SetupGameOverPanelSlidersAndSpeaker(
        AudioMixerGroup sfxGroup,
        AudioMixer mixer,
        Map7_VolumeSettings volumeSettings)
    {
        Map7_GameOver goScript = UnityEngine.Object.FindFirstObjectByType<Map7_GameOver>(FindObjectsInactive.Include);
        if (goScript == null)
        {
            Debug.LogWarning("[Map7] GameOverPanel bulunamadı.");
            return;
        }

        GameObject panel = goScript.gameObject;

        // Slayt 20: GameOverPanel üzerindeki 2D SFX AudioSource
        AudioSource endSpeaker = panel.GetComponent<AudioSource>();
        if (endSpeaker == null) endSpeaker = Undo.AddComponent<AudioSource>(panel);
        endSpeaker.playOnAwake = false;
        endSpeaker.loop = false;
        endSpeaker.spatialBlend = 0f;
        if (sfxGroup != null) endSpeaker.outputAudioMixerGroup = sfxGroup;

        // Sliderlara alt kısımda ferah yer açmak için ResultText ve PlayAgainButton konumlarını hizala
        Transform resultTr = panel.transform.Find("ResultText");
        if (resultTr is RectTransform rrt)
            rrt.anchoredPosition = new Vector2(0f, 125f);

        Transform btnTr = panel.transform.Find("PlayAgainButton");
        if (btnTr is RectTransform brt)
            brt.anchoredPosition = new Vector2(0f, -175f);

        // Slayt 43: MusicSlider (Pos 90, -330) ve SfxSlider (Pos 90, -395)
        Slider musicSlider = MakeOrUpdateVolumeSlider(panel.transform, "MusicSlider", "Müzik", new Vector2(90f, -330f));
        Slider sfxSlider = MakeOrUpdateVolumeSlider(panel.transform, "SfxSlider", "Efektler", new Vector2(90f, -395f));

        // Map7_VolumeSettings slotlarını ve OnValueChanged (Dynamic float) dinleyicilerini bağla
        SerializedObject vso = new SerializedObject(volumeSettings);
        vso.FindProperty("mixer").objectReferenceValue = mixer;
        vso.FindProperty("musicSlider").objectReferenceValue = musicSlider;
        vso.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        vso.ApplyModifiedPropertiesWithoutUndo();

        RebindSliderEvent(musicSlider, volumeSettings.SetMusic);
        RebindSliderEvent(sfxSlider, volumeSettings.SetSfx);

        panel.SetActive(false);
        EditorUtility.SetDirty(panel);
        EditorUtility.SetDirty(volumeSettings);
    }

    static Slider MakeOrUpdateVolumeSlider(Transform panel, string sliderName, string labelText, Vector2 anchoredPos)
    {
        Transform existing = panel.Find(sliderName);
        GameObject sliderObj;

        if (existing != null)
        {
            sliderObj = existing.gameObject;
        }
        else
        {
            DefaultControls.Resources uiRes = new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd")
            };
            sliderObj = DefaultControls.CreateSlider(uiRes);
            sliderObj.name = sliderName;
            sliderObj.layer = LayerMask.NameToLayer("UI");
            sliderObj.transform.SetParent(panel, false);
            Undo.RegisterCreatedObjectUndo(sliderObj, "Map7 " + sliderName);
        }

        RectTransform rt = (RectTransform)sliderObj.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(400f, 28f);

        // Dr. Doom temasına uygun zümrüt yeşili dolgu rengi
        Transform fillTr = sliderObj.transform.Find("Fill Area/Fill");
        if (fillTr != null && fillTr.GetComponent<Image>() != null)
            fillTr.GetComponent<Image>().color = new Color32(0x2E, 0x9E, 0x5B, 0xFF);

        Slider slider = sliderObj.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 0.8f;

        // Soluna TMP etiketi ("Müzik" / "Efektler")
        Transform lblTr = sliderObj.transform.Find("Label");
        GameObject lblObj;
        if (lblTr != null)
        {
            lblObj = lblTr.gameObject;
        }
        else
        {
            lblObj = new GameObject("Label", typeof(RectTransform));
            lblObj.layer = LayerMask.NameToLayer("UI");
            lblObj.transform.SetParent(sliderObj.transform, false);
        }

        RectTransform lrt = (RectTransform)lblObj.transform;
        lrt.anchorMin = new Vector2(0f, 0.5f);
        lrt.anchorMax = new Vector2(0f, 0.5f);
        lrt.pivot = new Vector2(1f, 0.5f);
        lrt.anchoredPosition = new Vector2(-24f, 0f);
        lrt.sizeDelta = new Vector2(220f, 44f);

        TextMeshProUGUI tmp = lblObj.GetComponent<TextMeshProUGUI>();
        if (tmp == null) tmp = lblObj.AddComponent<TextMeshProUGUI>();
        tmp.text = labelText;
        tmp.fontSize = 32f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.MidlineRight;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        return slider;
    }

    static void RebindSliderEvent(Slider slider, UnityEngine.Events.UnityAction<float> action)
    {
        for (int i = slider.onValueChanged.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(slider.onValueChanged, i);

        UnityEventTools.AddPersistentListener(slider.onValueChanged, action);
        EditorUtility.SetDirty(slider);
    }

    // ---------- Yardımcılar ----------

    static AudioClip LoadClip(string fileName)
    {
        string fullPath = SoundsDir + "/" + fileName;
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(fullPath);
        if (clip == null)
            Debug.LogWarning("[Map7] Ses dosyası bulunamadı: " + fullPath);
        return clip;
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    static void SetRef(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
