using UnityEngine;

// The camera seen from the rest of the game, split by who uses it.

public enum CameraState
{
    Frozen,
    Following,
    Returning
}

/// <summary>What a level object may ask of the camera.</summary>
public interface ICameraRig
{
    /// <summary>Starts following the player.</summary>
    void StartFollowing();

    /// <summary>Moves the camera's box: its centre and how far the player may go either side of it.</summary>
    void SetBounds(Vector3 center, float leftOffset, float rightOffset);
}

/// <summary>What the game manager tells the camera about the run.</summary>
public interface ICameraControl
{
    /// <summary>A run begins: the camera starts at the given centre and watches the player.</summary>
    void Initialize(Vector3 startCenter, float leftOffset, float rightOffset, Transform player);
    void PlayerDied();
    /// <summary>The player is back at the start: the camera returns there too.</summary>
    void Replay(Transform player);
}

/// <summary>Whether the camera follows the player right now.</summary>
public interface ICameraStateSource
{
    CameraState State { get; }
}

/// <summary>Where the camera box currently is. The camera controller follows it.</summary>
public interface ICameraBounds
{
    float CenterX { get; }
    float CenterY { get; }
}

/// <summary>Lets the camera manager steer the camera box.</summary>
public interface ICameraBoxControl
{
    void SetPlayer(Transform player);
    void SetCenter(Vector3 center);
    void SetOffsets(float left, float right);
}
