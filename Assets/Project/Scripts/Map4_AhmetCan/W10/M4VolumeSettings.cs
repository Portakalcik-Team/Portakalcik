using UnityEngine;                                                          // Unity'nin temel sınıfları (PlayerPrefs, Mathf)
using UnityEngine.Audio;                                                    // AudioMixer için
using UnityEngine.UI;                                                       // Slider için

// Müzik ve efekt sesi: bitiş ekranındaki iki slider mixer'ı kısar, değerleri hatırlar.
public class M4VolumeSettings : MonoBehaviour                               // Her zaman açık olan "Audio" nesnesine eklenen script
{
    // mixer ve bitiş ekranındaki iki slider
    [SerializeField] private AudioMixer mixer;                              // M4_GameMixer (MusicVolume / SfxVolume açık)
    [SerializeField] private Slider musicSlider;                            // Müzik slider'ı
    [SerializeField] private Slider sfxSlider;                              // Efekt slider'ı

    // kayıt adları; diğer haritalarla karışmasın diye M4_
    private const string MusicKey = "M4_music";                             // PlayerPrefs'te müzik değeri
    private const string SfxKey = "M4_sfx";                                 // PlayerPrefs'te efekt değeri

    void Start()                                                            // Awake değil: mixer Awake'te yapılan değişikliği yok sayar
    {
        // geçen seferki değerler, ilk seferde 0.8
        musicSlider.value = PlayerPrefs.GetFloat(MusicKey, 0.8f);           // Kayıtlı değeri oku, slider'ı oraya getir
        sfxSlider.value = PlayerPrefs.GetFloat(SfxKey, 0.8f);               // Aynısı efektler için
        SetMusic(musicSlider.value);                                        // Kimse dokunmadan önce de mixer'a ver
        SetSfx(sfxSlider.value);                                            // Efekt kanalına da
    }

    // slider'lar yeni değerleriyle bunları çağırır (Dynamic float)
    public void SetMusic(float value)                                       // public, tek float: slider'ın listesinde görünür
    {
        mixer.SetFloat("MusicVolume", ToDecibels(value));                   // Açılmış MusicVolume fader'ını desibel olarak ayarla
        PlayerPrefs.SetFloat(MusicKey, value);                              // Değeri hatırla: oyun kapansa da kalır
    }

    public void SetSfx(float value)                                         // Efektler için aynısı
    {
        mixer.SetFloat("SfxVolume", ToDecibels(value));                     // SfxVolume fader'ı
        PlayerPrefs.SetFloat(SfxKey, value);                                // Kaydet
    }

    // slider'daki 0..1 → mixer'ın desibeli
    float ToDecibels(float value)                                           // Sadece bu script kullanır
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;                // 1 → 0 dB · 0.5 → −6 dB · 0 → −80 dB
    }
}
