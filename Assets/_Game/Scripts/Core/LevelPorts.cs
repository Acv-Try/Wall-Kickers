using UnityEngine;

/// <summary>Where the first level puts the player and the camera when a run begins.</summary>
public readonly struct LevelStart
{
    public readonly Vector3 SpawnPosition;
    public readonly Vector3 CameraCenter;
    public readonly float CameraLeftOffset;
    public readonly float CameraRightOffset;

    public LevelStart(Vector3 spawnPosition, Vector3 cameraCenter, float cameraLeftOffset, float cameraRightOffset)
    {
        SpawnPosition = spawnPosition;
        CameraCenter = cameraCenter;
        CameraLeftOffset = cameraLeftOffset;
        CameraRightOffset = cameraRightOffset;
    }
}

/// <summary>What the game manager asks of whatever builds the levels.</summary>
public interface ILevelSource
{
    /// <summary>
    /// Clears the loaded levels and builds a fresh set for a new run.
    /// forcedLevelIndex, when not negative, puts that regular level in the second slot.
    /// </summary>
    LevelStart Build(int forcedLevelIndex = -1);

    /// <summary>
    /// Which regular level a player with this many checkpoints is on, or -1 while still on the
    /// start level. Used to bring a player who lost back to the level they failed on. Goes by
    /// checkpoints, not height: a player who falls to the deadline dies below the level they failed.
    /// </summary>
    int RegularLevelIndexAtCheckpoints(int checkpoints);
}
