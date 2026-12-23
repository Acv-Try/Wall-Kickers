using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays the game's sounds. Each kind of sound (music, character, gameplay, UI) gets one
/// AudioSource set up from its SoundData; effects go through PlayOneShot, so any number can
/// overlap and nothing has to be handed back. Looping data (music) plays on its source
/// directly, and an effect that must be stoppable early gets a source of its own.
/// </summary>
public class AudioManager : MonoBehaviour, ISfxPlayer
{
    [SerializeField] private SoundBank soundBank;
    [SerializeField] private SourceBank sourceBank;

    private readonly Dictionary<SoundData, AudioSource> sources = new Dictionary<SoundData, AudioSource>();
    private readonly Dictionary<Enum, AudioSource> trackedSources = new Dictionary<Enum, AudioSource>();

    /// <summary>Silences or restores every sound the game plays, music included.</summary>
    public static void SetMuted(bool muted) => AudioListener.volume = muted ? 0f : 1f;

    private void Awake()
    {
        soundBank.Initialize();
    }

    private void Start()
    {
        Play(GetSoundData(EType_SourceDataType.Music), EType_Music.Gameplay);
    }

    public SoundData GetSoundData(EType_SourceDataType type)
    {
        if (sourceBank == null)
        {
            Debug.LogWarning($"{name} source bank is null.");
            return null;
        }
        return sourceBank.GetData(type);
    }

    public void Play<T>(EType_SourceDataType source, T sfx) where T : Enum => Play(GetSoundData(source), sfx);

    public void PlayAndTrack<T>(EType_SourceDataType source, T sfx) where T : Enum => PlayAndTrack(GetSoundData(source), sfx);

    public void Play<T>(SoundData data, T type) where T : Enum
    {
        if (data == null) return;
        AudioClip clip = soundBank.GetClip(type);
        if (clip == null) return;

        AudioSource source = SourceFor(data);
        if (data.loop)
        {
            source.clip = clip;
            source.Play();
        }
        else
        {
            source.PlayOneShot(clip);
        }
    }

    public void PlayAndTrack<T>(SoundData data, T type) where T : Enum
    {
        if (data == null) return;
        AudioClip clip = soundBank.GetClip(type);
        if (clip == null) return;

        if (!trackedSources.TryGetValue(type, out AudioSource source))
        {
            source = CreateSource($"Tracked {type}", data);
            trackedSources[type] = source;
        }
        source.clip = clip;
        source.Play();
    }

    public void Stop<T>(T type) where T : Enum
    {
        if (trackedSources.TryGetValue(type, out AudioSource source))
            source.Stop();
    }

    private AudioSource SourceFor(SoundData data)
    {
        if (!sources.TryGetValue(data, out AudioSource source))
        {
            source = CreateSource(data.name, data);
            sources[data] = source;
        }
        return source;
    }

    private AudioSource CreateSource(string sourceName, SoundData data)
    {
        var child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        data.ApplyTo(source);
        return source;
    }
}

public enum EType_Gameplay_SFX
{
    C_Monkey_Jump,
    C_Monkey_JumpEffect,
    C_Monkey_Death,
    C_Monkey_Death_Explosion,
    Checkpoint_Reach,
    Checkpoint_Flag_Rise,// Still empty
    Coin_Collect,
    Land_Wall_Wood,
    Land_Wall_Crumble,
    Land_Wall_Bounce,
    Obstacle_Electrical,
}
public enum EType_UI_SFX
{
    Start_Button,
    Icons,
    PanelSlide,
    Audio_Button_On,
    Audio_Button_Off
}
public enum EType_Music
{
    Gameplay,
    CharacterAndMap_Choose_Menu
}
//BG is background
public enum EType_SourceDataType
{
    Music,
    Character,
    Gameplay,
    UI
}
