using System.Collections.Generic;
using UnityEngine;

/// <summary>Applies saved category levels to normalized clips, independently of playback fades.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
public sealed class AudioVolumeChannel : MonoBehaviour
{
    public enum Channel { Music, Sfx }
    public Channel channel;
    private AudioSource source;
    private float playbackGain = 1f;
    public float PlaybackGain => playbackGain;
    private static readonly HashSet<AudioVolumeChannel> Sources = new HashSet<AudioVolumeChannel>();
    public static float MusicVolume => PlayerPrefs.GetFloat("Audio.MusicVolume", 1f);
    public static float SfxVolume => PlayerPrefs.GetFloat("Audio.SfxVolume", 1f);

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        // Clip levels are baked; legacy source volumes must not undo normalization.
    }

    private void OnEnable()
    {
        Sources.Add(this);
        Apply();
    }

    private void OnDisable() { Sources.Remove(this); }

    public void SetChannel(Channel value)
    {
        channel = value;
        Apply();
    }

    public static AudioVolumeChannel Ensure(AudioSource audio, Channel category)
    {
        if (!audio) return null;
        var control = audio.GetComponent<AudioVolumeChannel>();
        if (!control) control = audio.gameObject.AddComponent<AudioVolumeChannel>();
        control.SetChannel(category);
        return control;
    }

    public void SetPlaybackGain(float value)
    {
        playbackGain = Mathf.Clamp01(value);
        Apply();
    }

    private void Apply()
    {
        if (source) source.volume = playbackGain * (channel == Channel.Music ? MusicVolume : SfxVolume);
    }

    public static void SetMusicVolume(float value) { SetVolume("Audio.MusicVolume", value); }
    public static void SetSfxVolume(float value) { SetVolume("Audio.SfxVolume", value); }

    private static void SetVolume(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
        foreach (var source in Sources) if (source) source.Apply();
    }
}
