using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class Map2_VolumeSettings : MonoBehaviour
{
    // the mixer, and the two sliders on the end screen
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    // Start, not Awake: the mixer ignores changes made in Awake
    void Start()
    {
        // last time's values - or 0.8 the very first time ("Map2_": other maps keep their own)
        musicSlider.value = PlayerPrefs.GetFloat("Map2_music", 0.8f);
        sfxSlider.value = PlayerPrefs.GetFloat("Map2_sfx", 0.8f);
        SetMusic(musicSlider.value);
        SetSfx(sfxSlider.value);
    }

    // the sliders call these, with their new value
    public void SetMusic(float value)
    {
        mixer.SetFloat("MusicVolume", ToDecibels(value));
        PlayerPrefs.SetFloat("Map2_music", value);
    }

    public void SetSfx(float value)
    {
        mixer.SetFloat("SfxVolume", ToDecibels(value));
        PlayerPrefs.SetFloat("Map2_sfx", value);
    }

    // 0..1 on the slider -> decibels for the mixer (0 would be minus infinity, so stop at -80)
    float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }
}
