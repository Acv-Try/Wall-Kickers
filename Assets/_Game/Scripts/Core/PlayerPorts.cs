using System;
using UnityEngine;

// The player seen from the rest of the game, split by who uses it.

/// <summary>What the game can read and listen to about the current player.</summary>
public interface IPlayerEvents
{
    /// <summary>The live player object, or null before the first spawn.</summary>
    Transform Current { get; }
    Vector3 Position { get; }

    event Action Died;
    event Action<Vector3> PositionChanged;
}

/// <summary>What the player object tells the game.</summary>
public interface IPlayerReports
{
    void ReportPosition(Vector3 position);
    void ReportDeath();
}

/// <summary>Told by the spawner which object is the player now.</summary>
public interface IPlayerRegistry
{
    void SetCurrent(Transform player);
}

/// <summary>Creates the player and puts it back after a death.</summary>
public interface IPlayerSpawner
{
    void SpawnAt(Vector3 position);
    void Respawn();
}
