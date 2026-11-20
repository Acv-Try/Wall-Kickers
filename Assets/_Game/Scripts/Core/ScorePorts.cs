using System;

// The checkpoint score of the current run, seen from the rest of the game.
// Split by who uses it: checkpoints report, the UI and level streaming listen,
// the game manager resets.

/// <summary>What the UI, the level streamer and the game manager can read and listen to.</summary>
public interface IScoreEvents
{
    /// <summary>Checkpoints reached in the current run.</summary>
    int Checkpoints { get; }

    event Action<int> CheckpointsChanged;

    /// <summary>
    /// The run's score was reset (respawn or new run). Carries the final count of the run
    /// that just ended, so listeners can save it. Checkpoints arm themselves again here.
    /// </summary>
    event Action<int> RunReset;
}

/// <summary>What a checkpoint tells the score.</summary>
public interface IScoreReports
{
    void ReportCheckpoint();
}

/// <summary>Lets the game manager start the score over.</summary>
public interface IScoreControl
{
    void ResetRun();
}
