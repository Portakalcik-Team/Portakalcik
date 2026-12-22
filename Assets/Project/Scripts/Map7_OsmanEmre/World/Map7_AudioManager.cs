using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

// Map 7 merkezi ses ve görsel kutlama yöneticisi (W10):
// - Arka plan müziğini (Map7_music_loop) döngüde çalar.
// - Oyuncunun 2D AudioSource'u üzerinden pickup, jump, hit, throw, splat efektlerini (rastgele pitch ile) çalar.
// - Meyve toplandığında ve çıkışta Map7_Popup ("+1" / "+3") ve Map7_Burst parçacık patlaması üretir.
// - Tur sonunda:
//     * Süre dolduysa (çıkışa ulaşılamadıysa): Map7_game_over1 + Map7_game_over2 aynı anda üst üste çalar.
//     * Süre bitmeden çıkışa ulaşıldıysa: Map7_level_complete1 + Map7_level_complete2 aynı anda üst üste çalar.
public class Map7_AudioManager : MonoBehaviour
{
    public static Map7_AudioManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Instance = null;
    }

    [Header("Mixer Grupları")]
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;

    [Header("Müzik")]
    [SerializeField] private AudioClip musicLoop;
    [SerializeField] private float baseMusicVolume = 0.4f;

    [Header("Oynanış Efektleri (SFX)")]
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip throwSound;
    [SerializeField] private AudioClip splatSound;

    [Header("Süre Doldu (Game Over: 2 ses aynı anda)")]
    [SerializeField] private AudioClip gameOverSound1;
    [SerializeField] private AudioClip gameOverSound2;

    [Header("Çıkışa Ulaşıldı (Level Complete: 2 ses aynı anda)")]
    [SerializeField] private AudioClip levelCompleteSound1;
    [SerializeField] private AudioClip levelCompleteSound2;

    [Header("Görsel Kutlama Prefab'ları")]
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Map7_Popup popupPrefab;

    private AudioSource musicSource;
    private AudioSource sfxSource;     // oyuncudaki veya bu objedeki 2D SFX hoparlörü
    private AudioSource endSource;     // GameOverPanel üzerindeki bitiş hoparlörü
    private bool hasMixer;

    void Awake()
    {
        Instance = this;
        musicSource = GetComponent<AudioSource>();
        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();

        hasMixer = musicGroup != null || sfxGroup != null;
        if (musicGroup != null) musicSource.outputAudioMixerGroup = musicGroup;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = baseMusicVolume;
        if (musicLoop != null && musicSource.clip == null) musicSource.clip = musicLoop;
    }

    void Start()
    {
        if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying)
            musicSource.Play();
    }

    public void RefreshFallbackVolumes(bool mixerAssigned)
    {
        hasMixer = mixerAssigned || musicGroup != null || sfxGroup != null;
        if (!hasMixer && musicSource != null)
            musicSource.volume = baseMusicVolume * Map7_VolumeSettings.MusicLinear;
    }

    float SfxScale()
    {
        return hasMixer ? 1f : Map7_VolumeSettings.SfxLinear;
    }

    AudioSource GetPlayerSfxSource()
    {
        if (sfxSource == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                sfxSource = p.GetComponent<AudioSource>();
                if (sfxSource == null) sfxSource = p.AddComponent<AudioSource>();
            }
            else
            {
                GameObject child = new GameObject("Map7_SfxSpeaker");
                child.transform.SetParent(transform, false);
                sfxSource = child.AddComponent<AudioSource>();
            }
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;   // Slayt 15: oyuncunun kendi sesleri 2D
        }
        if (sfxGroup != null && sfxSource.outputAudioMixerGroup != sfxGroup)
            sfxSource.outputAudioMixerGroup = sfxGroup;
        return sfxSource;
    }

    void PlayClip(AudioClip clip, float volume = 1f, float minPitch = 0.94f, float maxPitch = 1.06f)
    {
        if (clip == null) return;
        AudioSource src = GetPlayerSfxSource();
        if (src == null) return;
        src.pitch = Random.Range(minPitch, maxPitch);   // Slayt 59 Stretch: rastgele pitch
        src.PlayOneShot(clip, volume * SfxScale());
    }

    // ---------- Statik Oynanış Çağrıları ----------

    public static void PlayPickup(bool golden = false)
    {
        if (Instance == null) return;
        if (golden) Instance.PlayClip(Instance.pickupSound, 1f, 1.16f, 1.24f);
        else Instance.PlayClip(Instance.pickupSound, 0.85f, 0.93f, 1.07f);
    }

    public static void PlayJump()
    {
        if (Instance != null) Instance.PlayClip(Instance.jumpSound, 0.85f, 0.95f, 1.05f);
    }

    public static void PlayHit()
    {
        if (Instance != null) Instance.PlayClip(Instance.hitSound, 1f, 0.95f, 1.05f);
    }

    public static void PlayThrow()
    {
        if (Instance != null) Instance.PlayClip(Instance.throwSound, 0.9f, 0.94f, 1.06f);
    }

    public static void PlaySplat()
    {
        if (Instance != null) Instance.PlayClip(Instance.splatSound, 0.95f, 0.92f, 1.08f);
    }

    // W11: yeni dalga uyarısı (hit sesi, alçak perde: tehdit gibi duyulur ama temas sesiyle karışmaz)
    public static void PlayWaveWarning()
    {
        if (Instance != null) Instance.PlayClip(Instance.hitSound, 1f, 0.55f, 0.65f);
    }

    // W11: düşmana dokununca kaybedilen puanı oyuncunun üstünde kırmızı "-2" olarak göster
    public static void ShowPenalty(Vector3 spot, int points)
    {
        Map7_Popup prefab = Instance != null ? Instance.popupPrefab : null;
        Map7_Popup.Spawn(prefab, spot, "-" + points, new Color(1f, 0.3f, 0.3f));
    }

    // Tasarım kuralları: herhangi bir yazıyı (örn. canavar puanı "+180") yükselen popup olarak göster
    public static void ShowText(Vector3 spot, string text, Color color)
    {
        Map7_Popup prefab = Instance != null ? Instance.popupPrefab : null;
        Map7_Popup.Spawn(prefab, spot, text, color);
    }

    // Portakal bir şeye çarpınca küçük turuncu parçacık patlaması
    public static void HitBurst(Vector3 spot)
    {
        SpawnBurst(spot, new Color(1f, 0.5f, 0.1f), 0.6f);
    }

    // Tur bittiğinde çağrılır: arka plan müziğini durdurur ve kazanma/kaybetme durumuna göre 2 sesi AYNI ANDA çalar
    public static void PlayRoundEnd(bool won, GameObject panelObject)
    {
        if (Instance == null) return;

        // Bitiş müziklerinin kendi arka plan sesi olduğu için labirent döngü müziğini durdur
        if (Instance.musicSource != null) Instance.musicSource.Stop();

        AudioSource speaker = null;
        if (panelObject != null)
        {
            speaker = panelObject.GetComponent<AudioSource>();
            if (speaker == null) speaker = panelObject.AddComponent<AudioSource>();
        }
        if (speaker == null) speaker = Instance.GetPlayerSfxSource();
        if (speaker == null) return;

        speaker.playOnAwake = false;
        speaker.loop = false;
        speaker.spatialBlend = 0f;
        speaker.pitch = 1f;
        if (Instance.sfxGroup != null) speaker.outputAudioMixerGroup = Instance.sfxGroup;

        float sfxScale = Instance.SfxScale();
        float musicScale = Instance.hasMixer ? 1f : Map7_VolumeSettings.MusicLinear;
        if (won)
        {
            // Süre bitmeden çıkışa ulaşıldı -> level_complete1 (ses/efekt) ve level_complete2 (arka plan) aynı anda çalar
            if (Instance.levelCompleteSound1 != null) speaker.PlayOneShot(Instance.levelCompleteSound1, sfxScale);
            if (Instance.levelCompleteSound2 != null)
            {
                if (Instance.musicSource != null) Instance.musicSource.PlayOneShot(Instance.levelCompleteSound2, 0.85f * musicScale);
                else speaker.PlayOneShot(Instance.levelCompleteSound2, sfxScale);
            }
        }
        else
        {
            // Süre doldu (çıkışa ulaşılamadı) -> game_over1 (arka plan) ve game_over2 (Game Over sesi) aynı anda çalar
            if (Instance.gameOverSound2 != null) speaker.PlayOneShot(Instance.gameOverSound2, sfxScale);
            if (Instance.gameOverSound1 != null)
            {
                if (Instance.musicSource != null) Instance.musicSource.PlayOneShot(Instance.gameOverSound1, 0.9f * musicScale);
                else speaker.PlayOneShot(Instance.gameOverSound1, sfxScale);
            }
        }
    }

    // ---------- Görsel Kutlama (Popup + Burst) ----------

    public static void CelebrateFruit(Vector3 spot, int points, bool golden, Color fruitColor)
    {
        Color textColor = golden ? new Color(1f, 0.84f, 0.15f) : Color.white;
        Map7_Popup prefab = Instance != null ? Instance.popupPrefab : null;
        Map7_Popup.Spawn(prefab, spot + Vector3.up * 0.25f, "+" + points, textColor);

        // Büyük ödülde (Altın Portakal) tam parçacık patlaması, normal meyvede hafif parıltı
        if (golden) SpawnBurst(spot, new Color(1f, 0.82f, 0.2f), 1f);
        else SpawnBurst(spot, fruitColor, 0.55f);
    }

    public static void CelebrateExit(Vector3 spot)
    {
        SpawnBurst(spot + Vector3.up * 0.8f, new Color(0.3f, 1f, 0.55f), 1.3f);
    }

    static void SpawnBurst(Vector3 spot, Color color, float scaleMultiplier)
    {
        if (Instance != null && Instance.burstPrefab != null)
        {
            ParticleSystem ps = Instantiate(Instance.burstPrefab, spot, Quaternion.identity);
            ps.transform.localScale = Vector3.one * scaleMultiplier;
            var main = ps.main;
            main.startColor = color;
            return;
        }

        // Yedek parçacık patlaması (prefab henüz kurulmadıysa bile çalışır)
        GameObject go = new GameObject("Map7_Burst_Runtime");
        go.transform.position = spot;
        ParticleSystem p = go.AddComponent<ParticleSystem>();
        var m = p.main;
        m.duration = 1f;
        m.loop = false;
        m.startLifetime = 0.8f;
        m.startSpeed = 6f * scaleMultiplier;
        m.startSize = 0.28f * scaleMultiplier;
        m.startColor = color;
        m.gravityModifier = 1f;
        m.stopAction = ParticleSystemStopAction.Destroy;

        var em = p.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.RoundToInt(26 * scaleMultiplier)) });

        var sh = p.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.3f;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr != null && GraphicsSettings.currentRenderPipeline != null && GraphicsSettings.currentRenderPipeline.defaultParticleMaterial != null)
            psr.sharedMaterial = GraphicsSettings.currentRenderPipeline.defaultParticleMaterial;
    }
}
