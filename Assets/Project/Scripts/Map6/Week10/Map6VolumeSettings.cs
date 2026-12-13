using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// Hafta 10: AudioMixer üzerindeki MusicVolume ve SfxVolume parametrelerini slider ile yönetir ve PlayerPrefs'te saklar
public class Map6VolumeSettings : MonoBehaviour
{
    [Header("Ses Karıştırıcı ve Slider Özelliği")]
    [SerializeField] private AudioMixer mixer = null;
    [SerializeField] private Slider musicSlider = null;
    [SerializeField] private Slider sfxSlider = null;

    void Start()
    {
        // AudioMixer Awake() içindeki değişiklikleri yok saydığı için Start() kullanılır
        float savedMusic = PlayerPrefs.GetFloat("music", 0.8f);
        float savedSfx = PlayerPrefs.GetFloat("sfx", 0.8f);

        if (musicSlider != null) musicSlider.value = savedMusic;
        if (sfxSlider != null) sfxSlider.value = savedSfx;

        SetMusic(savedMusic);
        SetSfx(savedSfx);
    }

    // MusicSlider OnValueChanged (Dynamic float) çağırır
    public void SetMusic(float value)
    {
        if (mixer != null)
        {
            mixer.SetFloat("MusicVolume", ToDecibels(value));
        }
        PlayerPrefs.SetFloat("music", value);
    }

    // SfxSlider OnValueChanged (Dynamic float) çağırır
    public void SetSfx(float value)
    {
        if (mixer != null)
        {
            mixer.SetFloat("SfxVolume", ToDecibels(value));
        }
        PlayerPrefs.SetFloat("sfx", value);
    }

    // 0..1 aralığındaki slider değerini desibele (-80..0 dB) çevirir
    float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }
}
