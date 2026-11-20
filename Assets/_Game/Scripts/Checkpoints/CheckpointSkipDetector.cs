using UnityEngine;

/// <summary>
/// Decides whether the player skipped a level's checkpoint wall by standing on the first wall
/// of the next level. It only decides; the caller completes the checkpoint.
/// </summary>
public class CheckpointSkipDetector
{
    public bool IsSkipped(Level previous, Level current, Vector3 playerPosition)
    {
        if (previous == null || current == null) return false;
        if (playerPosition.y <= previous.TopMarker.position.y) return false;
        if (!current.IsFirstWallOccupied) return false;
        if (!previous.IsCheckpointSkipped) return false;
        return true;
    }
}
