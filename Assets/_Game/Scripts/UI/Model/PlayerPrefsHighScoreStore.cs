using UnityEngine;

public sealed class PlayerPrefsHighScoreStore : IHighScoreStore
{
    public const string Key = "HighestScore";
    private const int DefaultScore = 1;

    public int Load() => PlayerPrefs.GetInt(Key, DefaultScore);

    public void Save(int score) => PlayerPrefs.SetInt(Key, score);

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
