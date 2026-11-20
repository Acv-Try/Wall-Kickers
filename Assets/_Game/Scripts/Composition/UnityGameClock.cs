using UnityEngine;

/// <summary>Pauses the game by stopping Unity's time.</summary>
public sealed class UnityGameClock : IGameClock
{
    public void SetPaused(bool paused) => Time.timeScale = paused ? 0f : 1f;
}
