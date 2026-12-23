using UnityEngine;

/// <summary>Keeps the mute choice in PlayerPrefs.</summary>
public sealed class PlayerPrefsMuteStore : IMuteStore
{
    public const string Key = "SoundMuted";

    public bool Load() => PlayerPrefs.GetInt(Key, 0) == 1;

    public void Save(bool muted)
    {
        PlayerPrefs.SetInt(Key, muted ? 1 : 0);
        PlayerPrefs.Save();
    }
}
