using System;
using UnityEngine;

/// <summary>
/// Knows which object is the player and passes on what it reports. The player talks
/// to it through IPlayerReports, everything else listens through IPlayerEvents.
/// Replaces the events that lived on the PlayerManager singleton.
/// </summary>
public sealed class PlayerTracker : IPlayerEvents, IPlayerReports, IPlayerRegistry
{
    private Vector3 lastPosition;

    public Transform Current { get; private set; }

    public Vector3 Position => Current != null ? Current.position : lastPosition;

    public event Action Died;
    public event Action<Vector3> PositionChanged;

    public void SetCurrent(Transform player)
    {
        Current = player;
        if (player != null) lastPosition = player.position;
    }

    public void ReportPosition(Vector3 position)
    {
        lastPosition = position;
        PositionChanged?.Invoke(position);
    }

    public void ReportDeath() => Died?.Invoke();
}
