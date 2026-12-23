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
/// A bag of indices: each comes out once, in random order, until the bag is empty, and then
/// all of them go back in.
/// </summary>
public sealed class ShuffleBag
{
    private readonly int count;
    private readonly IRandomSource random;
    private readonly List<int> unused = new List<int>();

    public ShuffleBag(int count, IRandomSource random)
    {
        this.count = count;
        this.random = random;
        Refill();
    }

    public int Take()
    {
        if (unused.Count == 0) Refill();

        int slot = random.Range(0, unused.Count);
        int index = unused[slot];
        unused.RemoveAt(slot);
        return index;
    }

    /// <summary>Takes a specific index out, so it is not handed out again this round.</summary>
    public void Remove(int index)
    {
        unused.Remove(index);
        if (unused.Count == 0) Refill();
    }

    public void Refill()
    {
        unused.Clear();
        for (int i = 0; i < count; i++)
            unused.Add(i);
    }
}

/// <summary>
/// Decides which level comes next and when the window of loaded levels moves up. It knows
/// nothing about prefabs or scenes: it picks indices and numbers. Each level, start levels
/// included, is used once before any repeats, and the checkpoint numbers go up by ten.
/// </summary>
public sealed class LevelStream
{
    public const int CheckpointStep = 10;

    private readonly int levelCount;
    private readonly int windowSize;
    private readonly int minCheckpointsToAdvance;
    private readonly ShuffleBag startBag;
    private readonly ShuffleBag regularBag;
    // the regular levels of this run, in the order they were placed
    private readonly List<int> runOrder = new List<int>();
    private int nextCheckpointValue;

    public LevelStream(int startLevelCount, int levelCount, int windowSize, int minCheckpointsToAdvance, IRandomSource random)
    {
        if (startLevelCount <= 0) throw new ArgumentException("At least one start level is needed.", nameof(startLevelCount));
        if (levelCount <= 0) throw new ArgumentException("At least one regular level is needed.", nameof(levelCount));

        this.levelCount = levelCount;
        this.windowSize = windowSize;
        this.minCheckpointsToAdvance = minCheckpointsToAdvance;
        // the start bag lives across runs: every start level is played before one repeats
        startBag = new ShuffleBag(startLevelCount, random);
        regularBag = new ShuffleBag(levelCount, random);
        Begin();
    }

    /// <summary>Starts a new run: every regular level is available again and numbering restarts.</summary>
    public void Begin()
    {
        regularBag.Refill();
        runOrder.Clear();
        nextCheckpointValue = CheckpointStep;
    }

    /// <summary>The level a run starts on. Takes the first checkpoint number.</summary>
    public LevelPick PickStart() => new LevelPick(startBag.Take(), nextCheckpointValue);

    /// <summary>The next regular level, never repeating one until all have been used.</summary>
    public LevelPick PickNext() => Place(regularBag.Take());

    /// <summary>A specific level in the next slot, used to bring a player back to where they failed.</summary>
    public LevelPick PickForced(int index)
    {
        if (index < 0 || index >= levelCount) throw new ArgumentOutOfRangeException(nameof(index));

        regularBag.Remove(index);
        return Place(index);
    }

    /// <summary>
    /// The regular level a player with this many checkpoints is on, or -1 while still on the
    /// start level. Each level ends with the wall numbered CheckpointStep higher than the last,
    /// so 41 checkpoints means past wall 40, on the level that ends at wall 50.
    /// </summary>
    public int RegularIndexAtCheckpoints(int checkpoints)
    {
        int slot = checkpoints / CheckpointStep - 1; // 0..9 is the start level
        if (slot < 0 || runOrder.Count == 0) return -1;
        return runOrder[Math.Min(slot, runOrder.Count - 1)];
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

    private LevelPick Place(int index)
    {
        runOrder.Add(index);
        nextCheckpointValue += CheckpointStep;
        return new LevelPick(index, nextCheckpointValue);
    }
}
