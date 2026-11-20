using System;
using UnityEngine;

// The player seen by the objects that use it, split by who uses it.

/// <summary>What a wall may know about and ask of the player that touches it.</summary>
public interface IWallRider
{
    Vector3 Position { get; }
    /// <summary>Launches the player away from the wall.</summary>
    void JumpFromBounce();
    /// <summary>Makes the player ride on the given object (null lets go).</summary>
    void SetCarrier(Transform carrier);
}

/// <summary>What the touch input tells the player.</summary>
public interface IJumpInput
{
    void HandleTouchBegan();
    void HandleTouchHeld();
}

/// <summary>What the player reports about its motion, for animation and sound.</summary>
public interface IPlayerMotionEvents
{
    event Action<sbyte> OnJump;
    event Action<sbyte> OnDoubleJump;
    event Action OnWallTouched;
    event Action OnFloorTouched;
    event Action OnFloorLeft;
    event Action OnDied;
}
