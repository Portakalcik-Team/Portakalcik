using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class M10AudioManager : MonoBehaviour
{
    public static M10AudioManager Instance { get; private set; }
    public static bool IsSettingsOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        IsSettingsOpen = false;
    }

    private const string PrefMusicVol = "m10_vol_music";
    private const string PrefSfxVol = "m10_vol_sfx";
    private const string PrefMonsterVol = "m10_vol_monster";

    [Header("Ana Ses Kanalları (0 - 1)")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float monsterVolume = 0.6f;

    [Header("Oyuncu ve Dünya Sesleri")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip shootClip;
    [SerializeField] private AudioClip equipClip;
    [SerializeField] private AudioClip finishClip;

    [Header("Korku Arka Plan Efektleri (Aralıklı)")]
    [SerializeField] private AudioClip screamClip;
    [SerializeField] private AudioClip horrorSfxClip;
    [SerializeField] private float minAmbientInterval = 12f;
    [SerializeField] private float maxAmbientInterval = 24f;
    [SerializeField, Range(0f, 1f)] private float ambientScareVolume = 0.45f;

    [Header("Canavar Sesleri")]
    [SerializeField] private AudioClip monsterFootstepClip;
    [SerializeField] private AudioClip monsterBiteClip;
    [SerializeField] private AudioClip monsterScreamingClip;

    [Header("Ses Düzeyleri (Klip Bazlı İnce Ayar)")]
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] private float shootVolume = 0.75f;
    [SerializeField, Range(0f, 1f)] private float equipVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float finishVolume = 0.95f;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float biteVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float screamingVolume = 0.35f;

    private AudioSource musicSource;
    private float baseMusicVolume = 0.4f;
    private AudioSource sfxSource;
    private AudioSource finishSource;
    private AudioClip doorOpenClip;
    private float nextAmbientScareTime;
    private bool playScreamNext = false;
    private bool finishSilenced = false;

    private Texture2D panelBgTex;
    private Texture2D iconBgTex;
    private Texture2D accentTex;

    public float MonsterVolume => monsterVolume;

    public static M10AudioManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        M10AudioManager existing = FindFirstObjectByType<M10AudioManager>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject audioObj = GameObject.Find("Audio");
        if (audioObj == null) audioObj = new GameObject("M10AudioManager");
        Instance = audioObj.AddComponent<M10AudioManager>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        IsSettingsOpen = false;
        finishSilenced = false;

        // Kaydedilmiş ses ayarlarını yükle
        musicVolume = PlayerPrefs.GetFloat(PrefMusicVol, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(PrefSfxVol, sfxVolume);
        monsterVolume = PlayerPrefs.GetFloat(PrefMonsterVol, monsterVolume);

        ResolveMissingClips();
        SetupAudioSources();
        ApplyMusicVolume();

        nextAmbientScareTime = Time.time + Random.Range(8f, 15f);
        playScreamNext = Random.value > 0.5f;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            IsSettingsOpen = false;
        }
    }

    private void SetupAudioSources()
    {
        // Mevcut arka plan müziği AudioSource'unu bul
        musicSource = GetComponent<AudioSource>();
        if (musicSource != null)
        {
            baseMusicVolume = musicSource.volume > 0.01f ? musicSource.volume : 0.4f;
        }

        // Ayrı 2D SFX kanalı
        sfxSource = GetOrCreateChildSource("M10_SFX_Source", true);

        // Sadece bitiş müziği için özel kanal (diğer her şey susturulunca temiz çalsın)
        finishSource = GetOrCreateChildSource("M10_Finish_Source", true);
    }

    private AudioSource GetOrCreateChildSource(string childName, bool ignorePause)
    {
        Transform child = transform.Find(childName);
        AudioSource src = child != null ? child.GetComponent<AudioSource>() : null;

        if (src == null)
        {
            GameObject obj = new GameObject(childName);
            obj.transform.SetParent(transform);
            obj.transform.localPosition = Vector3.zero;
            src = obj.AddComponent<AudioSource>();
        }

        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = ignorePause;
        return src;
    }

    private void ApplyMusicVolume()
    {
        if (musicSource != null && !finishSilenced)
        {
            musicSource.volume = baseMusicVolume * musicVolume;
        }
    }

    private void ApplyLiveMonsterVolume()
    {
        foreach (Map10Enemy enemy in FindObjectsByType<Map10Enemy>(FindObjectsSortMode.None))
        {
            if (enemy == null) continue;
            AudioSource src = enemy.GetComponent<AudioSource>();
            if (src != null)
            {
                src.volume = monsterVolume;
            }
        }
    }

    private void SaveAudioPrefs()
    {
        PlayerPrefs.SetFloat(PrefMusicVol, musicVolume);
        PlayerPrefs.SetFloat(PrefSfxVol, sfxVolume);
        PlayerPrefs.SetFloat(PrefMonsterVol, monsterVolume);
    }

    private void ResolveMissingClips()
    {
#if UNITY_EDITOR
        if (jumpClip == null) jumpClip = LoadAudio("M10jump.mp3");
        if (shootClip == null) shootClip = LoadAudio("M10shoot.mp3");
        if (equipClip == null) equipClip = LoadAudio("M10equip.mp3");
        if (finishClip == null) finishClip = LoadAudio("M10bitiş.mp3");
        if (screamClip == null) screamClip = LoadAudio("M10scream.mp3");
        if (horrorSfxClip == null) horrorSfxClip = LoadAudio("M10horror_sfx.mp3");
        if (monsterFootstepClip == null) monsterFootstepClip = LoadAudio("M10monster_footstep.mp3");
        if (monsterBiteClip == null) monsterBiteClip = LoadAudio("M10monster_bite.mp3");
        if (monsterScreamingClip == null) monsterScreamingClip = LoadAudio("M10monster_screaming.mp3");
#endif
    }

#if UNITY_EDITOR
    private static AudioClip LoadAudio(string fileName)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Project/Map10Audio/" + fileName);
    }
#endif

    void Update()
    {
        // Tab tuşu ile Ses Ayarları panelini aç / kapat
        if (!finishSilenced && !M10Round.Stopped && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            ToggleSettingsPanel();
        }

        if (finishSilenced || M10Round.Stopped || Time.timeScale <= 0f) return;

        if (Time.time >= nextAmbientScareTime)
        {
            PlayRandomAmbientHorror();
            nextAmbientScareTime = Time.time + Random.Range(minAmbientInterval, maxAmbientInterval);
        }
    }

    public void ToggleSettingsPanel()
    {
        IsSettingsOpen = !IsSettingsOpen;
        if (IsSettingsOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!M10Round.Stopped && !finishSilenced)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void CloseSettingsPanel()
    {
        if (!IsSettingsOpen) return;
        IsSettingsOpen = false;
        if (!M10Round.Stopped && !finishSilenced)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void PlayRandomAmbientHorror()
    {
        if (finishSilenced || sfxSource == null) return;

        AudioClip clipToPlay = null;
        if (playScreamNext && screamClip != null)
        {
            clipToPlay = screamClip;
        }
        else if (horrorSfxClip != null)
        {
            clipToPlay = horrorSfxClip;
        }
        else
        {
            clipToPlay = screamClip;
        }

        playScreamNext = !playScreamNext;
        if (clipToPlay != null)
        {
            sfxSource.pitch = Random.Range(0.95f, 1.05f);
            sfxSource.PlayOneShot(clipToPlay, ambientScareVolume * sfxVolume);
        }
    }

    public void PlayJump()
    {
        if (finishSilenced) return;
        Play2D(jumpClip, jumpVolume * sfxVolume, 0.96f, 1.05f);
    }

    public void PlayShoot()
    {
        if (finishSilenced) return;
        Play2D(shootClip, shootVolume * sfxVolume, 0.94f, 1.06f);
    }

    public void PlayEquip()
    {
        if (finishSilenced) return;
        Play2D(equipClip, equipVolume * sfxVolume, 0.98f, 1.04f);
    }

    /// <summary>
    /// Finishe gelince sahnedeki tüm diğer sesleri susturup sadece M10bitiş müziğini çalar.
    /// </summary>
    public void PlayFinishAndSilenceAll()
    {
        finishSilenced = true;
        IsSettingsOpen = false;

        // Sahnedeki tüm AudioSource'ları sustur (bitiş kanalı hariç)
        AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        for (int i = 0; i < allSources.Length; i++)
        {
            AudioSource src = allSources[i];
            if (src != null && src != finishSource)
            {
                src.Stop();
            }
        }

        if (finishSource != null && finishClip != null)
        {
            finishSource.Stop();
            finishSource.clip = finishClip;
            finishSource.loop = true;
            finishSource.pitch = 1f;
            finishSource.volume = finishVolume * Mathf.Max(0.25f, musicVolume);
            finishSource.Play();
        }
    }

    public void PlayFinish()
    {
        PlayFinishAndSilenceAll();
    }

    public void PlayMonsterScreaming(AudioSource monsterSource)
    {
        if (finishSilenced) return;
        PlayOnMonster(monsterSource, monsterScreamingClip, screamingVolume, 0.94f, 1.06f);
    }

    public void PlayMonsterFootstep(AudioSource monsterSource)
    {
        if (finishSilenced) return;
        PlayOnMonster(monsterSource, monsterFootstepClip, footstepVolume, 0.9f, 1.1f);
    }

    public void PlayMonsterBite(AudioSource monsterSource)
    {
        if (finishSilenced) return;
        PlayOnMonster(monsterSource, monsterBiteClip, biteVolume, 0.95f, 1.05f);
    }

    public void PlayWaveWarning()
    {
        if (finishSilenced || sfxSource == null) return;
        AudioClip clip = horrorSfxClip != null ? horrorSfxClip : (screamClip != null ? screamClip : monsterScreamingClip);
        if (clip != null)
        {
            sfxSource.pitch = 1.08f;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(0.75f * sfxVolume));
        }
    }

    public void PlayDoorOpen()
    {
        if (finishSilenced || sfxSource == null) return;
        if (doorOpenClip == null) doorOpenClip = BuildMetalDoorClip();
        if (doorOpenClip != null)
        {
            sfxSource.pitch = Random.Range(0.95f, 1.05f);
            sfxSource.PlayOneShot(doorOpenClip, Mathf.Clamp01(0.85f * sfxVolume));
        }
    }

    private static AudioClip BuildMetalDoorClip()
    {
        int sampleRate = 44100;
        float duration = 0.85f;
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[totalSamples];

        System.Random rng = new System.Random(1024);
        float lp = 0f;
        float hpPrev = 0f;
        float prevSample = 0f;

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float sig = 0f;

            // 1. Kilit açılma metalik çınlaması (0.00 - 0.14 sn)
            if (t < 0.16f)
            {
                float env = Mathf.Exp(-t * 28f);
                sig += (Mathf.Sin(2f * Mathf.PI * 340f * t) * 0.45f +
                        Mathf.Sin(2f * Mathf.PI * 620f * t) * 0.35f +
                        Mathf.Sin(2f * Mathf.PI * 1090f * t) * 0.25f) * env;
            }

            // 2. Ağır demir sürgü / ray gıcırtısı (0.04 - 0.72 sn)
            if (t >= 0.04f && t <= 0.74f)
            {
                float u = (t - 0.04f) / 0.70f;
                float slideEnv = Mathf.Sin(u * Mathf.PI) * 0.65f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.86f + white * 0.14f;
                float hp = lp - hpPrev * 0.72f;
                hpPrev = lp;

                float metalRes = Mathf.Sin(2f * Mathf.PI * (115f + 45f * Mathf.Sin(u * 11f)) * t) * 0.28f;
                sig += (hp * 1.45f + metalRes) * slideEnv;
            }

            // 3. Kapının sonuna vurma metalik tok sesi (0.66 - 0.85 sn)
            if (t >= 0.66f)
            {
                float dt = t - 0.66f;
                float thudEnv = Mathf.Exp(-dt * 22f);
                sig += (Mathf.Sin(2f * Mathf.PI * 92f * dt) * 0.55f +
                        Mathf.Sin(2f * Mathf.PI * 275f * dt) * 0.25f) * thudEnv;
            }

            // Hafif yumuşatma
            sig = Mathf.Clamp(sig * 0.65f + prevSample * 0.2f, -0.95f, 0.95f);
            prevSample = sig;
            samples[i] = sig;
        }

        AudioClip clip = AudioClip.Create("M10_MetalDoorOpen", totalSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void Play2D(AudioClip clip, float volume, float minPitch, float maxPitch)
    {
        if (sfxSource == null || clip == null || volume <= 0.001f) return;
        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, volume);
    }

    private void PlayOnMonster(AudioSource monsterSource, AudioClip clip, float clipVolume, float minPitch, float maxPitch)
    {
        if (clip == null || clipVolume <= 0.001f || monsterVolume <= 0.001f) return;

        if (monsterSource != null && monsterSource.isActiveAndEnabled)
        {
            monsterSource.volume = monsterVolume;
            monsterSource.pitch = Random.Range(minPitch, maxPitch);
            monsterSource.PlayOneShot(clip, clipVolume);
        }
        else if (sfxSource != null)
        {
            sfxSource.pitch = Random.Range(minPitch, maxPitch);
            sfxSource.PlayOneShot(clip, clipVolume * monsterVolume);
        }
    }

    private void EnsureTextures()
    {
        if (panelBgTex == null)
        {
            panelBgTex = new Texture2D(1, 1);
            panelBgTex.SetPixel(0, 0, new Color(0.08f, 0.08f, 0.12f, 0.92f));
            panelBgTex.Apply();
        }
        if (iconBgTex == null)
        {
            iconBgTex = new Texture2D(1, 1);
            iconBgTex.SetPixel(0, 0, new Color(0.14f, 0.14f, 0.2f, 0.85f));
            iconBgTex.Apply();
        }
        if (accentTex == null)
        {
            accentTex = new Texture2D(1, 1);
            accentTex.SetPixel(0, 0, new Color(1f, 0.55f, 0.1f, 1f));
            accentTex.Apply();
        }
    }

    void OnGUI()
    {
        if (finishSilenced) return;

        EnsureTextures();

        // Sağ üst köşede köşeleri kesik kırmızı korku temalı ses ikonu butonu
        float btnWidth = 134f;
        float btnHeight = 40f;
        float btnX = Screen.width - btnWidth - 20f;
        float btnY = 20f;

        Texture2D btnTex = M10HudStyle.GetChamferedPanel(
            "audio_btn", 134, 40, 12,
            new Color(0.14f, 0.03f, 0.05f, 0.90f),
            new Color(0.05f, 0.02f, 0.03f, 0.95f),
            new Color(0.85f, 0.16f, 0.14f, 0.96f),
            new Color(1f, 0.35f, 0.14f, 1f),
            false, true
        );
        GUI.DrawTexture(new Rect(btnX, btnY, btnWidth, btnHeight), btnTex);

        GUIStyle btnStyle = new GUIStyle(GUI.skin.label);
        btnStyle.fontSize = 13;
        btnStyle.fontStyle = FontStyle.Bold;
        btnStyle.alignment = TextAnchor.MiddleCenter;
        btnStyle.normal.textColor = new Color(1f, 0.92f, 0.86f);
        btnStyle.hover.textColor = new Color(1f, 0.78f, 0.32f);

        string iconLabel = IsSettingsOpen ? "SES [KAPAT]" : "SES [TAB]";
        if (GUI.Button(new Rect(btnX, btnY, btnWidth, btnHeight), iconLabel, btnStyle))
        {
            ToggleSettingsPanel();
        }

        if (!IsSettingsOpen) return;

        // Ses Ayarları Paneli (3 ayrı slider bar)
        float panelW = 290f;
        float panelH = 245f;
        float panelX = Screen.width - panelW - 20f;
        float panelY = btnY + btnHeight + 10f;

        GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), panelBgTex);
        GUI.Box(new Rect(panelX, panelY, panelW, panelH), "");

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 16;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(1f, 0.72f, 0.2f);
        GUI.Label(new Rect(panelX + 14f, panelY + 10f, 180f, 24f), "🔊 Ses Ayarları", titleStyle);

        if (GUI.Button(new Rect(panelX + panelW - 66f, panelY + 10f, 54f, 22f), "Kapat"))
        {
            CloseSettingsPanel();
        }

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 13;
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = Color.white;

        float prevMusic = musicVolume;
        float prevSfx = sfxVolume;
        float prevMonster = monsterVolume;

        // 1. Müzik Slider
        GUI.Label(new Rect(panelX + 14f, panelY + 46f, 260f, 20f), $"🎵 Müzik: %{Mathf.RoundToInt(musicVolume * 100f)}", labelStyle);
        musicVolume = GUI.HorizontalSlider(new Rect(panelX + 14f, panelY + 68f, panelW - 28f, 18f), musicVolume, 0f, 1f);

        // 2. SFX Slider
        GUI.Label(new Rect(panelX + 14f, panelY + 96f, 260f, 20f), $"💥 SFX (Zıplama/Atış/Ortam): %{Mathf.RoundToInt(sfxVolume * 100f)}", labelStyle);
        sfxVolume = GUI.HorizontalSlider(new Rect(panelX + 14f, panelY + 118f, panelW - 28f, 18f), sfxVolume, 0f, 1f);

        // 3. Canavar Sesleri Slider
        GUI.Label(new Rect(panelX + 14f, panelY + 146f, 260f, 20f), $"👹 Canavar Sesleri: %{Mathf.RoundToInt(monsterVolume * 100f)}", labelStyle);
        monsterVolume = GUI.HorizontalSlider(new Rect(panelX + 14f, panelY + 168f, panelW - 28f, 18f), monsterVolume, 0f, 1f);

        if (!Mathf.Approximately(prevMusic, musicVolume) ||
            !Mathf.Approximately(prevSfx, sfxVolume) ||
            !Mathf.Approximately(prevMonster, monsterVolume))
        {
            ApplyMusicVolume();
            ApplyLiveMonsterVolume();
            SaveAudioPrefs();
        }

        // Varsayılan butonu ve kısayol notu
        if (GUI.Button(new Rect(panelX + 14f, panelY + 202f, 110f, 26f), "Varsayılan"))
        {
            musicVolume = 0.8f;
            sfxVolume = 0.8f;
            monsterVolume = 0.6f;
            ApplyMusicVolume();
            ApplyLiveMonsterVolume();
            SaveAudioPrefs();
        }

        GUIStyle hintStyle = new GUIStyle(GUI.skin.label);
        hintStyle.fontSize = 11;
        hintStyle.alignment = TextAnchor.MiddleRight;
        hintStyle.normal.textColor = new Color(0.75f, 0.75f, 0.8f);
        GUI.Label(new Rect(panelX + 130f, panelY + 204f, panelW - 144f, 22f), "Aç/Kapat: [Tab]", hintStyle);
    }
}
