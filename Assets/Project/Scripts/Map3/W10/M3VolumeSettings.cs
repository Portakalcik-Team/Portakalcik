using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class M3VolumeSettings : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    void Start()
    {
        musicSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("Map3_music", 0.8f));
        sfxSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("Map3_sfx", 0.8f));
        SetMusic(musicSlider.value);
        SetSfx(sfxSlider.value);
    }

    public void SetMusic(float value)
    {
        mixer.SetFloat("MusicVolume", ToDecibels(value));
        PlayerPrefs.SetFloat("Map3_music", value);
    }

    public void SetSfx(float value)
    {
        mixer.SetFloat("SfxVolume", ToDecibels(value));
        PlayerPrefs.SetFloat("Map3_sfx", value);
    }

    static float ToDecibels(float value)
    {
        return 20f * Mathf.Log10(Mathf.Max(value, 0.0001f));
    }

    void OnDisable()
    {
        PlayerPrefs.Save();
    }
}
