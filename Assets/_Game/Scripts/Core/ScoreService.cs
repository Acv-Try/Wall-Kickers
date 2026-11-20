using System;

/// <summary>
/// Counts the checkpoints of the current run. Plain C#, created once per scene by
/// GameInstaller. Replaces CheckpointManager and LevelManager.TotalCheckpoints.
/// </summary>
public sealed class ScoreService : IScoreEvents, IScoreReports, IScoreControl
{
    public int Checkpoints { get; private set; }

    public event Action<int> CheckpointsChanged;
    public event Action<int> RunReset;

    public void ReportCheckpoint()
    {
        Checkpoints++;
        CheckpointsChanged?.Invoke(Checkpoints);
    }

    public void ResetRun()
    {
        int final = Checkpoints;
        Checkpoints = 0;
        RunReset?.Invoke(final);
        CheckpointsChanged?.Invoke(Checkpoints);
    }
}
