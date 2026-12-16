using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class Map0VolumeSettings : MonoBehaviour
{
    const string MusicKey = "Map0_music";
    const string SfxKey = "Map0_sfx";

    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    void Start()
    {
        musicSlider.value = PlayerPrefs.GetFloat(MusicKey, 0.8f);
        sfxSlider.value = PlayerPrefs.GetFloat(SfxKey, 0.8f);
        SetMusic(musicSlider.value);
        SetSfx(sfxSlider.value);
    }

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

    float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }
}
