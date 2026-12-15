using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// Seviye 9: müzik ve efekt sesi — iki kaydırıcı, bir sonraki oyunda da hatırlanır (Hafta 10)
public class Map9VolumeSettings : MonoBehaviour
{
    // mixer ve bitiş ekranındaki iki kaydırıcı
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    // Map9'a özel anahtarlar — diğer haritaların ayarlarıyla karışmasın
    private const string MusicKey = "Map9_music";
    private const string SfxKey = "Map9_sfx";

    void Start()
    {
        // geçen seferki değerler — ilk seferde 0.8
        // (Awake değil Start: mixer Awake'te yapılan değişikliği unutur)
        musicSlider.value = PlayerPrefs.GetFloat(MusicKey, 0.8f);
        sfxSlider.value = PlayerPrefs.GetFloat(SfxKey, 0.8f);
        SetMusic(musicSlider.value);
        SetSfx(sfxSlider.value);
    }

    // kaydırıcılar bunları yeni değerleriyle çağırır (Dynamic float)
    public void SetMusic(float value)
    {
        mixer.SetFloat("MusicVolume", ToDecibels(value));
        PlayerPrefs.SetFloat(MusicKey, value);
    }

    public void SetSfx(float value)
    {
        mixer.SetFloat("SfxVolume", ToDecibels(value));
        PlayerPrefs.SetFloat(SfxKey, value);
    }

    // kaydırıcıdaki 0..1 → mixer'ın desibeli: 1 → 0 dB · 0.5 → −6 dB · 0 → −80 dB
    float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }
}
