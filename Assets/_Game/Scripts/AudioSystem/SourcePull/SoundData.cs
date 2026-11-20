using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(fileName = "SoundData", menuName = "Scriptable Objects/Audio/SoundData")]
public class SoundData : ScriptableObject
{
    public AudioClip clip;
    public AudioMixerGroup mixerGroup;
    public bool loop;

    public bool frequentSound;
    public int maxInstances = 3;

    public bool mute;
    public bool bypassEffects;
    public bool bypassListenerEffects;
    public bool bypassReverbZones;

    [Range(0, 256)] public int priority = 128;
    [Range(0f, 1f)] public float volume = 1f;
    [Range(-3f, 3f)] public float pitch = 1f;
    [Range(-1f, 1f)] public float panStereo;
    [Range(0f, 1f)] public float spatialBlend;
    [Range(0f, 1.1f)] public float reverbZoneMix = 1f;
    [Range(0f, 5f)] public float dopplerLevel = 1f;
    [Range(0f, 360f)] public float spread;

    public float minDistance = 1f;
    public float maxDistance = 500f;
    public AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic;

    public bool ignoreListenerVolume;
    public bool ignoreListenerPause;

    /// <summary>Sets up an AudioSource to play sounds with these settings.</summary>
    public void ApplyTo(AudioSource source)
    {
        source.playOnAwake = false;
        source.outputAudioMixerGroup = mixerGroup;
        source.loop = loop;

        source.mute = mute;
        source.bypassEffects = bypassEffects;
        source.bypassListenerEffects = bypassListenerEffects;
        source.bypassReverbZones = bypassReverbZones;

        source.priority = priority;
        source.volume = Mathf.Clamp01(volume);
        source.pitch = Mathf.Clamp(pitch, -3f, 3f);
        source.panStereo = panStereo;
        source.spatialBlend = spatialBlend;
        source.reverbZoneMix = reverbZoneMix;
        source.dopplerLevel = dopplerLevel;
        source.spread = spread;

        source.minDistance = minDistance;
        source.maxDistance = Mathf.Max(maxDistance, minDistance);
        source.rolloffMode = rolloffMode;

        source.ignoreListenerVolume = ignoreListenerVolume;
        source.ignoreListenerPause = ignoreListenerPause;
    }
}
