using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// W10: Bitiş ekranındaki iki ses ayarı (müzik ve efektler). Seçilen değerler hatırlanır.
public class Map5VolumeSettings : MonoBehaviour
{
    // mixer ve bitiş ekranındaki iki slider
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    void Start()
    {
        // geçen seferki değerler, ilk açılışta 0.8 (Map5'e özel isimlerle)
        musicSlider.value = PlayerPrefs.GetFloat("Map5_music", 0.8f);
        sfxSlider.value = PlayerPrefs.GetFloat("Map5_sfx", 0.8f);
        SetMusic(musicSlider.value);
        SetSfx(sfxSlider.value);
    }

    // slider'lar yeni değerleriyle bunları çağırır
    public void SetMusic(float value)
    {
        mixer.SetFloat("MusicVolume", ToDecibels(value));
        PlayerPrefs.SetFloat("Map5_music", value);
    }

    public void SetSfx(float value)
    {
        mixer.SetFloat("SfxVolume", ToDecibels(value));
        PlayerPrefs.SetFloat("Map5_sfx", value);
    }

    // slider'daki 0..1 değerini mixer'ın desibeline çevirir
    float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }
}
