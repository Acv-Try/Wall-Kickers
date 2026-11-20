using System;
using System.Collections.Generic;

/// <summary>Source of random numbers, so level picking can be tested with a fixed sequence.</summary>
public interface IRandomSource
{
    /// <summary>A whole number from minInclusive up to, but not including, maxExclusive.</summary>
    int Range(int minInclusive, int maxExclusive);
}

/// <summary>One level the stream chose: which prefab, and the number on its checkpoint wall.</summary>
public readonly struct LevelPick
{
    public readonly int Index;
    public readonly int CheckpointValue;

    public LevelPick(int index, int checkpointValue)
    {
        Index = index;
        CheckpointValue = checkpointValue;
    }
}

/// <summary>
/// Decides which level comes next and when the window of loaded levels moves up. It knows
/// nothing about prefabs or scenes: it picks indices and numbers. Each regular level is used
/// once before any repeats, and the checkpoint numbers go up by ten.
/// </summary>
public sealed class LevelStream
{
    public const int CheckpointStep = 10;

    private readonly int startLevelCount;
    private readonly int levelCount;
    private readonly int windowSize;
    private readonly int minCheckpointsToAdvance;
    private readonly IRandomSource random;
    private readonly List<int> unused = new List<int>();
    private int nextCheckpointValue;

    public LevelStream(int startLevelCount, int levelCount, int windowSize, int minCheckpointsToAdvance, IRandomSource random)
    {
        if (startLevelCount <= 0) throw new ArgumentException("At least one start level is needed.", nameof(startLevelCount));
        if (levelCount <= 0) throw new ArgumentException("At least one regular level is needed.", nameof(levelCount));

        this.startLevelCount = startLevelCount;
        this.levelCount = levelCount;
        this.windowSize = windowSize;
        this.minCheckpointsToAdvance = minCheckpointsToAdvance;
        this.random = random;
        Begin();
    }

    /// <summary>Starts a new run: every level is available again and numbering restarts.</summary>
    public void Begin()
    {
        Refill();
        nextCheckpointValue = CheckpointStep;
    }

    /// <summary>The level a run starts on. Takes the first checkpoint number.</summary>
    public LevelPick PickStart() => new LevelPick(random.Range(0, startLevelCount), nextCheckpointValue);

    /// <summary>The next regular level, never repeating one until all have been used.</summary>
    public LevelPick PickNext()
    {
        if (unused.Count == 0) Refill();

        int slot = random.Range(0, unused.Count);
        int index = unused[slot];
        unused.RemoveAt(slot);

        nextCheckpointValue += CheckpointStep;
        return new LevelPick(index, nextCheckpointValue);
    }

    /// <summary>A specific level in the next slot, used to bring a player back to where they failed.</summary>
    public LevelPick PickForced(int index)
    {
        if (index < 0 || index >= levelCount) throw new ArgumentOutOfRangeException(nameof(index));

        unused.Remove(index);
        nextCheckpointValue += CheckpointStep;
        return new LevelPick(index, nextCheckpointValue);
    }

    /// <summary>
    /// True when the player has passed the middle of the level they are on, far enough into
    /// the run, so the oldest level can go and a new one can be added on top.
    /// </summary>
    public bool ShouldAdvance(int loadedCount, int checkpoints, float playerY, float middleLevelY)
    {
        if (loadedCount < windowSize) return false;
        if (checkpoints < minCheckpointsToAdvance) return false;
        return playerY > middleLevelY;
    }

    private void Refill()
    {
        unused.Clear();
        for (int i = 0; i < levelCount; i++)
            unused.Add(i);
    }
}
