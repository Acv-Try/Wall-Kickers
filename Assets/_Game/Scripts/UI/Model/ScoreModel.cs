using System;

public interface IHighScoreStore
{
    int Load();
    void Save(int score);
}

/// <summary>Current run score and the best score ever reached.</summary>
public sealed class ScoreModel
{
    private readonly IHighScoreStore store;

    public int Score { get; private set; }
    public int HighScore { get; private set; }

    public event Action<int> ScoreChanged;
    public event Action<int> HighScoreChanged;

    public ScoreModel(IHighScoreStore store)
    {
        this.store = store;
        HighScore = store.Load();
    }

    public void SetScore(int score)
    {
        if (score == Score) return;
        Score = score;
        ScoreChanged?.Invoke(Score);
    }

    /// <summary>Raises the high score if the given score beats it, and saves it.</summary>
    public void Submit(int score)
    {
        if (score <= HighScore) return;
        HighScore = score;
        store.Save(HighScore);
        HighScoreChanged?.Invoke(HighScore);
    }
}
