using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds and moves the window of loaded levels. LevelStream decides which level comes next
/// and when the window moves; this class owns the level prefabs and spawns or removes
/// instances through the LevelGenerator. GameInstaller hands in its dependencies.
/// </summary>
public class LevelManager : MonoBehaviour, ILevelSource
{
    [SerializeField] private List<Level> startLevels;
    [SerializeField] private List<Level> levels;
    [SerializeField] private Vector3Int initHeightCount;
    [Tooltip("The level window only moves up once the run has this many checkpoints.")]
    [SerializeField] private int minCheckpointsToStream = 20;

    private const int WindowSize = 3;

    private LevelGenerator levelGenerator;
    private IPlayerEvents player;
    private IScoreEvents score;
    private LevelStream stream;
    private readonly CheckpointSkipDetector skipDetector = new CheckpointSkipDetector();

    private readonly List<Level> generated = new List<Level>(WindowSize);
    private Vector3Int heightCount;

    public void Construct(LevelGenerator levelGenerator, IPlayerEvents player, IScoreEvents score, IRandomSource random)
    {
        Unsubscribe();
        this.levelGenerator = levelGenerator;
        this.player = player;
        this.score = score;
        stream = new LevelStream(startLevels.Count, levels.Count, WindowSize, minCheckpointsToStream, random);
        player.PositionChanged += OnPlayerMoved;
        score.RunReset += OnRunReset;
    }

    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (player != null) player.PositionChanged -= OnPlayerMoved;
        if (score != null) score.RunReset -= OnRunReset;
    }

    public LevelStart Build(int forcedLevelIndex = -1)
    {
        levelGenerator.Reset();
        heightCount = initHeightCount;

        for (int i = 0; i < generated.Count; i++)
            Destroy(generated[i].gameObject);
        generated.Clear();

        stream.Begin();

        LevelPick first = stream.PickStart();
        Level firstLevel = AddLevel(startLevels[first.Index], first, true);

        for (int i = 1; i < WindowSize; i++)
        {
            LevelPick pick = (i == 1 && forcedLevelIndex >= 0)
                ? stream.PickForced(forcedLevelIndex)
                : stream.PickNext();
            AddLevel(levels[pick.Index], pick, false);
        }

        return new LevelStart(
            firstLevel.PlayerSpawnPosition.position,
            firstLevel.CameraCenter.position,
            firstLevel.InitialLeftOffset,
            firstLevel.InitialRightOffset);
    }

    // a new run over the same levels: their checkpoints count from zero again
    private void OnRunReset(int finalCheckpoints)
    {
        foreach (var level in generated)
            level.ResetCheckpointsCount();
    }

    private void OnPlayerMoved(Vector3 playerPosition)
    {
        if (generated.Count < WindowSize) return;

        var middleLevel = generated[1]; // the level the player is currently on
        float middleY = (middleLevel.BottomMarker.position.y + middleLevel.TopMarker.position.y) * 0.5f;

        if (!stream.ShouldAdvance(generated.Count, score.Checkpoints, playerPosition.y, middleY)) return;

        RemoveOldestLevel();
        LevelPick pick = stream.PickNext();
        AddLevel(levels[pick.Index], pick, false);
    }

    public int RegularLevelIndexAt(float worldY)
    {
        Level nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (Level level in generated)
        {
            float bottom = level.BottomMarker.position.y;
            float top = level.TopMarker.position.y;
            if (worldY >= bottom && worldY <= top) return level.SourceIndex;

            float distance = Mathf.Min(Mathf.Abs(worldY - bottom), Mathf.Abs(worldY - top));
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = level;
            }
        }
        return nearest != null ? nearest.SourceIndex : -1;
    }

    private void HandleLevelFirstWallEntered(Level current)
    {
        int index = generated.IndexOf(current);
        if (index <= 0) return; // no previous level to check against
        Level previous = generated[index - 1];
        if (!skipDetector.IsSkipped(previous, current, player.Position)) return;

        previous.LevelCheckpoint.CompleteViaSkip();
        current.ClearFirstWallSignal();
    }

    private Level AddLevel(Level prefab, LevelPick pick, bool isStartLevel)
    {
        Vector3Int origin = heightCount - new Vector3Int(
            prefab.levelData.bottomMarkerColumn,
            prefab.levelData.bottomMarkerRow,
            0);

        Level instance = levelGenerator.SpawnLevel(prefab, origin);
        // start levels come from their own list, so they have no index among the regular ones
        instance.SourceIndex = isStartLevel ? -1 : pick.Index;
        // set on the instance: writing it to the prefab would change the asset
        instance.LevelCheckpoint.SetCheckPointText(pick.CheckpointValue);

        heightCount = origin + new Vector3Int(
            prefab.levelData.topMarkerColumn,
            prefab.levelData.topMarkerRow,
            0);
        instance.OnFirstWallEntered += HandleLevelFirstWallEntered;
        generated.Add(instance);
        return instance;
    }

    private void RemoveOldestLevel()
    {
        if (generated.Count == 0) return;
        var oldest = generated[0];
        oldest.OnFirstWallEntered -= HandleLevelFirstWallEntered;
        generated.RemoveAt(0);
        levelGenerator.RemoveLevel(oldest);
    }
}
