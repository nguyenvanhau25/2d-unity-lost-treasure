using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class AudioManagerr : DinoBehaviourScript
{
    protected static AudioManagerr instance;
    public static AudioManagerr Instance => instance;
    [SerializeField] protected Sound[] musicSound, sfxSound;
    [SerializeField] protected AudioSource musicSource, sfxSource, footStepSource;
    public AudioSource FootStepSource => footStepSource;
    public AudioSource SfxSource => sfxSource;
    protected override void Start()
    {
        base.Start();
        this.ClockMusic();
        // Nhạc nền từng vùng đất do SceneAtmosphereDirector điều khiển; chỉ dùng nhạc cũ khi không có Director.
        if (SceneAtmosphereDirector.Instance == null && LostTreasureSceneHelper.IsAncientCave(SceneManager.GetActiveScene().name))
        {
            OpenMusic();
            PlayMusic("MusicInsideCave");
        }
    }
    protected override void Awake()
    {
        base.Awake();
        if (AudioManagerr.instance != null) Debug.LogWarning("Only 1 AudioManagerr allow to exist");
        AudioManagerr.instance = this;
        
    }
    public void ClockMusic()
    {
        if (this.musicSource != null) this.musicSource.gameObject.SetActive(false);
    }
    public void OpenMusic()
    {
        // Director tự chuyển nhạc khám phá/chiến đấu theo khoảng cách tới Boss nên không bật nguồn nhạc cũ chồng lên.
        if (SceneAtmosphereDirector.Instance != null) return;
        if (this.musicSource != null) this.musicSource.gameObject.SetActive(true);
    }
    public void PlayMusic(string name)
    {
        if (this.musicSource == null) return;
        Sound s = Array.Find(musicSound, sound => sound.soundName.ToString() == name);
        if (s == null) return;
        this.musicSource.clip = s.clip;
        this.musicSource.Play();
    }
    public void PlayMusic(string name, float volume)
    {
        if (this.musicSource == null) return;
        Sound s = Array.Find(musicSound, sound => sound.soundName.ToString() == name);
        if (s == null) return;
        this.musicSource.clip = s.clip;
        this.musicSource.volume = volume;
        this.musicSource.Play();
    }
    public void StopMusic()
    {
        if (this.musicSource != null) this.musicSource.Stop();
    }
    public void PlaySFX(string name)
    {
        if (this.sfxSource == null) return;
        Sound s = this.FindSfx(name);
        if (s == null) return;
        this.sfxSource.PlayOneShot(s.clip);
    }
    public void PlaySFX(string name, float volume)
    {
        if (this.sfxSource == null) return;
        Sound s = this.FindSfx(name);
        if (s == null) return;
        this.sfxSource.PlayOneShot(s.clip, volume);
    }
    protected Sound FindSfx(string name)
    {
        // "SelectSound"/"StartSound" không có trong enum SelectSound nên trước đây bị im lặng.
        if (name == "SelectSound") name = SelectSound.Pickup.ToString();
        else if (name == "StartSound") name = SelectSound.ResonanceSkill.ToString();

        Sound s = Array.Find(sfxSound, sound => sound.soundName.ToString() == name && sound.clip != null);
        if (s != null) return s;

        // Scene thiếu clip (vd: Victory, ClickBtn) thì lấy từ thư viện chung trong AtmosphereProfile.
        AtmosphereProfile profile = AtmosphereProfile.Load();
        if (profile == null || profile.sfxLibrary == null) return null;
        return Array.Find(profile.sfxLibrary, sound => sound.soundName.ToString() == name && sound.clip != null);
    }
    private void OnDestroy()
    {
        if (AudioManagerr.instance == this) AudioManagerr.instance = null;
    }
}
