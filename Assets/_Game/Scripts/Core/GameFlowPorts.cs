using System;

// The game-side view of the game flow. Split by who uses it, so a class only
// depends on the part it needs. The UI has its own ports in UI/MVVM/GameUiPorts.cs.

public enum GamePhase
{
    /// <summary>Player is spawned and waiting for the first tap.</summary>
    Ready,
    Playing,
    Paused,
    /// <summary>Player died and is about to be put back at the spawn point.</summary>
    Respawning,
    /// <summary>The run is over, the lose screen is shown.</summary>
    Lost
}

/// <summary>What game objects can read and listen to.</summary>
public interface IGameFlowEvents
{
    GamePhase Phase { get; }

    /// <summary>The player died but the run goes on: put the player back.</summary>
    event Action RespawnRequested;
    /// <summary>The player is back at the spawn point.</summary>
    event Action Respawned;
    /// <summary>The lose screen asked for a whole new run.</summary>
    event Action RestartRequested;
    /// <summary>The run is over: the lose screen is shown.</summary>
    event Action RunLost;
}

/// <summary>What the game tells the flow.</summary>
public interface IGameFlowReports
{
    void ReportFirstTouch();
    void ReportPlayerDeath(int checkpointsReached);
    void ReportRespawned();
}

/// <summary>Stops and resumes game time. Keeps GameFlow free of UnityEngine.</summary>
public interface IGameClock
{
    void SetPaused(bool paused);
}

/// <summary>
/// Implemented by a component on a spawned object that needs the service T.
/// The spawner calls Inject right after the object is created, before its Start.
/// </summary>
public interface IInjectable<T>
{
    void Inject(T service);
}

/// <summary>Hands dependencies to a freshly spawned object and its children.</summary>
public interface ISpawnInitializer
{
    void Initialize(UnityEngine.GameObject root);
}

/// <summary>The rules that decide whether a death ends the run.</summary>
public readonly struct RunRules
{
    /// <summary>At or past this many checkpoints, any death ends the run.</summary>
    public readonly int ProgressSaveCheckpoint;
    /// <summary>This many deaths in one run ends it.</summary>
    public readonly int MaxDeathsBeforeFullRestart;

    public RunRules(int progressSaveCheckpoint, int maxDeathsBeforeFullRestart)
    {
        ProgressSaveCheckpoint = progressSaveCheckpoint;
        MaxDeathsBeforeFullRestart = maxDeathsBeforeFullRestart;
    }
}
