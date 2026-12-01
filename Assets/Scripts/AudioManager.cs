using System.Collections.Generic;
using UnityEngine;

/// <summary>Música e efeitos sonoros (todos gerados para o projeto, em Resources/Audio). Persiste entre as cenas.</summary>
public sealed class AudioManager : MonoBehaviour
{
    private static AudioManager instance;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource music;
    private AudioSource[] sfx;
    private int nextSfx;
    private string currentMusic;

    private static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject audioObject = new GameObject("Áudio");
                DontDestroyOnLoad(audioObject);
                instance = audioObject.AddComponent<AudioManager>();
                instance.Setup();
            }
            return instance;
        }
    }

    private void Setup()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        ApplyVolumes();
        sfx = new AudioSource[6];
        for (int i = 0; i < sfx.Length; i++)
        {
            sfx[i] = gameObject.AddComponent<AudioSource>();
            sfx[i].playOnAwake = false;
        }
        ApplyMute();
    }

    public static void Play(string clipName, float volume = 1f, float pitchVariation = 0f)
    {
        AudioManager manager = Instance;
        AudioClip clip = manager.Clip(clipName);
        if (clip == null) return;
        AudioSource source = manager.sfx[manager.nextSfx];
        manager.nextSfx = (manager.nextSfx + 1) % manager.sfx.Length;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.PlayOneShot(clip, volume * Curve(SaveSystem.Data.sfxVolume));
    }

    public static void PlayMusic(string clipName)
    {
        AudioManager manager = Instance;
        if (manager.currentMusic == clipName && manager.music.isPlaying) return;
        manager.currentMusic = clipName;
        manager.music.clip = manager.Clip(clipName);
        if (manager.music.clip != null) manager.music.Play();
    }

    public static void ToggleMute()
    {
        SaveSystem.Data.muted = !SaveSystem.Data.muted;
        SaveSystem.Save();
        Instance.ApplyMute();
    }

    public static bool Muted { get { return SaveSystem.Data.muted; } }

    /// <summary>Muda o volume (0 a 1) da música ou dos efeitos e salva.</summary>
    public static void SetVolume(bool isMusic, float value)
    {
        value = Mathf.Clamp01(Mathf.Round(value * 10f) / 10f);
        if (isMusic) SaveSystem.Data.musicVolume = value; else SaveSystem.Data.sfxVolume = value;
        SaveSystem.Save();
        Instance.ApplyVolumes();
        if (!isMusic) Play("fruit", .8f);
    }

    public static float GetVolume(bool isMusic) { return isMusic ? SaveSystem.Data.musicVolume : SaveSystem.Data.sfxVolume; }

    // O ouvido percebe volume de forma logarítmica: a curva ao quadrado deixa os níveis baixos mais finos
    private static float Curve(float level) { return level * level; }
    private void ApplyVolumes() { if (music != null) music.volume = .4f * Curve(SaveSystem.Data.musicVolume); }

    private void ApplyMute() { AudioListener.volume = SaveSystem.Data.muted ? 0f : 1f; }

    private AudioClip Clip(string clipName)
    {
        if (clips.TryGetValue(clipName, out AudioClip clip)) return clip;
        clip = Resources.Load<AudioClip>("Audio/" + clipName);
        if (clip == null) Debug.LogWarning("Som não encontrado: " + clipName);
        clips[clipName] = clip;
        return clip;
    }
}
