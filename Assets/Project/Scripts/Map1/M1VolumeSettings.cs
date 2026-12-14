using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// Her zaman açık duran "Audio" objesine ekle (müzik objesi).
// İki sürgü (müzik, efekt) mikseri ayarlar. Değerler PlayerPrefs ile saklanır: oyunu kapatıp açsan da hatırlar.
public class M1VolumeSettings : MonoBehaviour
{
    // mikser ve end screen'deki iki sürgü
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    void Start()
    {
        // son seferki değerler, ilk seferde 0.8. Anahtarlar "m1_" ile başlar: diğer haritalarla karışmasın
        musicSlider.value = PlayerPrefs.GetFloat("m1_music", 0.8f);
        sfxSlider.value = PlayerPrefs.GetFloat("m1_sfx", 0.8f);
        SetMusic(musicSlider.value);
        SetSfx(sfxSlider.value);
    }

    // sürgüler yeni değeriyle bunları çağırır
    public void SetMusic(float value)
    {
        mixer.SetFloat("MusicVolume", ToDecibels(value));
        PlayerPrefs.SetFloat("m1_music", value);
    }

    public void SetSfx(float value)
    {
        mixer.SetFloat("SfxVolume", ToDecibels(value));
        PlayerPrefs.SetFloat("m1_sfx", value);
    }

    // sürgüde 0..1, mikser desibel ister: 1 -> 0 dB, 0.5 -> -6 dB, 0 -> -80 dB (sessiz)
    float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }
}
