using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// Map 7 ses düzeyi ayarları (W10: Slayt 45 VolumeSettings).
// GameOverPanel üzerindeki Müzik ve Efektler sliderlarını okur, logaritmik desibele çevirip
// Map7_GameMixer'a yazar ve PlayerPrefs ("Map7_music", "Map7_sfx") ile hatırlar.
public class Map7_VolumeSettings : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    private const string MusicKey = "Map7_music";
    private const string SfxKey = "Map7_sfx";

    public static float MusicLinear { get; private set; } = 0.8f;
    public static float SfxLinear { get; private set; } = 0.8f;

    public void Configure(AudioMixer audioMixer, Slider music, Slider sfx)
    {
        mixer = audioMixer;
        musicSlider = music;
        sfxSlider = sfx;
    }

    void Start()
    {
        // Awake değil Start: AudioMixer, Awake içinde yapılan değişiklikleri yok sayar (Slayt 46)
        float m = PlayerPrefs.GetFloat(MusicKey, 0.8f);
        float s = PlayerPrefs.GetFloat(SfxKey, 0.8f);

        if (musicSlider != null) musicSlider.SetValueWithoutNotify(m);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s);

        SetMusic(m);
        SetSfx(s);
    }

    // MusicSlider On Value Changed (Dynamic float) burayı çağırır
    public void SetMusic(float value)
    {
        MusicLinear = Mathf.Clamp01(value);
        if (mixer != null) mixer.SetFloat("MusicVolume", ToDecibels(MusicLinear));
        PlayerPrefs.SetFloat(MusicKey, MusicLinear);

        if (Map7_AudioManager.Instance != null)
            Map7_AudioManager.Instance.RefreshFallbackVolumes(mixer != null);
    }

    // SfxSlider On Value Changed (Dynamic float) burayı çağırır
    public void SetSfx(float value)
    {
        SfxLinear = Mathf.Clamp01(value);
        if (mixer != null) mixer.SetFloat("SfxVolume", ToDecibels(SfxLinear));
        PlayerPrefs.SetFloat(SfxKey, SfxLinear);

        if (Map7_AudioManager.Instance != null)
            Map7_AudioManager.Instance.RefreshFallbackVolumes(mixer != null);
    }

    // 0..1 slider değeri -> AudioMixer için desibel (-80 dB .. 0 dB)
    float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }
}
