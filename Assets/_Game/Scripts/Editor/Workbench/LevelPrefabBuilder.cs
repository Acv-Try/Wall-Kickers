using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Numbers every step needs, derived from the workbench without creating anything.</summary>
public sealed class BuildData
{
    public LevelWorkbench Workbench;
    public ShaftRow[] Profile;
    public LevelMarkers Markers;
    public Vector2 CellSize;
    public Vector2 Offset;
    public Vector2 EndWallColliderCenter;

    public static BuildData Create(LevelWorkbench wb)
    {
        var data = new BuildData
        {
            Workbench = wb,
            Profile = ShaftAnalyzer.Profile(wb.source),
            Markers = ShaftAnalyzer.Markers(wb.source),
            CellSize = wb.cellSize
        };

        if (wb.levelTemplate != null)
        {
            if (wb.levelTemplate.TryGetComponent(out Level level)) data.Offset = level.SpawnOffset;
            var endWall = wb.levelTemplate.GetComponentInChildren<CheckpointWall>(true);
            if (endWall != null && endWall.TryGetComponent(out BoxCollider2D box))
            {
                Vector3 s = endWall.transform.lossyScale;
                data.EndWallColliderCenter = Vector2.Scale(box.offset, new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y)));
            }
        }
        return data;
    }

    /// <summary>Level-local position of a tile's centre.</summary>
    public Vector2 CellCenter(Vector2Int cell) =>
        new Vector2((cell.x + 0.5f) * CellSize.x - Offset.x, (cell.y + 0.5f) * CellSize.y - Offset.y);

    /// <summary>Level-local position of a wall's centre, free or tile placed.</summary>
    public Vector2 PlacementCenter(WallPlacement p) => p.Center(CellSize) - Offset;

    public float ShaftCenterX(int row)
    {
        if (row >= 0 && row < Profile.Length && Profile[row].HasBush)
            return Profile[row].Center * CellSize.x - Offset.x;
        return (Markers.Valid ? Markers.BottomColumn + 0.5f : 0f) * CellSize.x - Offset.x;
    }

    public WallPlacement? EndWallPlacement()
    {
        WallPlacement? found = null;
        foreach (var p in Workbench.placements)
        {
            var kind = Workbench.catalog != null ? Workbench.catalog.Find(p.kindId) : null;
            if (kind != null && kind.isEndWall) found = p;
        }
        return found;
    }

    /// <summary>Where the middle of the end wall goes: where it was placed, or a default near the top.</summary>
    public Vector2 EndWallCenter()
    {
        var placement = EndWallPlacement();
        if (placement.HasValue) return PlacementCenter(placement.Value);

        int row = Mathf.Max(Markers.BottomRow + 1, Markers.TopRow - 2);
        return new Vector2(ShaftCenterX(row), (row + 0.5f) * CellSize.y - Offset.y);
    }

    public float BottomMarkerY => Markers.BottomRow * CellSize.y - Offset.y;
    public float TopMarkerY => Markers.TopRow * CellSize.y - Offset.y;
    public float EndWallRootY => EndWallCenter().y - EndWallColliderCenter.y;
}

public sealed class BuildContext
{
    public BuildData Data;
    public GameObject Root;
    public Level Level;
    public SerializedObject LevelSO;
    public LevelWorkbench Workbench => Data.Workbench;
}

public interface ILevelBuildStep
{
    string Name { get; }
    /// <summary>What this step will do, without doing it. Feeds the dry run.</summary>
    IEnumerable<string> Plan(BuildData data);
    void Apply(BuildContext ctx);
}

public sealed class LevelBuildResult
{
    public bool Success;
    public string Path;
    public string Message;
    public GameObject Prefab;
}

public static class LevelPrefabBuilder
{
    public static IReadOnlyList<ILevelBuildStep> Steps { get; } = new ILevelBuildStep[]
    {
        new AssignDataStep(),
        new MarkersStep(),
        new EndWallStep(),
        new WallsStep(),
        new ScoreCheckpointsStep(),
        new CameraCheckpointsStep()
    };

    public static List<string> Plan(LevelWorkbench wb)
    {
        var lines = new List<string>();
        var data = BuildData.Create(wb);
        foreach (var step in Steps)
            lines.AddRange(step.Plan(data));

        string path = LevelPrefabNaming.Resolve(wb, out bool exists, out bool replaces);
        lines.Add(replaces
            ? $"Output: {path} (REPLACES the existing prefab, hand edits are lost)"
            : exists
                ? $"Output: {path} (a numbered copy, the original name is taken)"
                : $"Output: {path} (new)");
        return lines;
    }

    public static LevelBuildResult Build(LevelWorkbench wb)
    {
        if (EditorApplication.isPlaying)
            return new LevelBuildResult { Message = "Stop play mode before making a prefab." };

        string path = LevelPrefabNaming.Resolve(wb, out _, out _);
        LevelPrefabNaming.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(wb.levelTemplate, scene);
            // unpack the outermost level only, so the saved file is a standalone prefab
            // (not a variant of the template) while nested checkpoint groups stay prefabs
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            instance.name = Path.GetFileNameWithoutExtension(path);

            var level = instance.GetComponent<Level>();
            var ctx = new BuildContext
            {
                Data = BuildData.Create(wb),
                Root = instance,
                Level = level,
                LevelSO = new SerializedObject(level)
            };

            foreach (var step in Steps)
                step.Apply(ctx);

            var saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
            AssetDatabase.Refresh();
            return new LevelBuildResult { Success = saved != null, Path = path, Prefab = saved, Message = saved != null ? "Created " + path : "Saving the prefab failed." };
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}

public static class LevelPrefabNaming
{
    public static string NextFreeLevelName(string folder)
    {
        int max = 0;
        foreach (string file in Directory.Exists(folder) ? Directory.GetFiles(folder, "*.prefab") : new string[0])
        {
            var m = Regex.Match(Path.GetFileNameWithoutExtension(file), @"^Level_(\d+)$");
            if (m.Success) max = Mathf.Max(max, int.Parse(m.Groups[1].Value));
        }
        return "Level_" + (max + 1);
    }

    /// <summary>Picks the output path. An existing name gets a numbered copy unless overwrite is on.</summary>
    public static string Resolve(LevelWorkbench wb, out bool nameExists, out bool replaces)
    {
        string folder = wb.outputFolder.TrimEnd('/', '\\');
        string baseName = string.IsNullOrWhiteSpace(wb.levelName) ? NextFreeLevelName(folder) : wb.levelName.Trim();
        string path = $"{folder}/{baseName}.prefab";

        nameExists = File.Exists(path);
        replaces = nameExists && wb.overwrite;
        if (nameExists && !wb.overwrite)
        {
            int n = 2;
            while (File.Exists($"{folder}/{baseName}_{n}.prefab")) n++;
            path = $"{folder}/{baseName}_{n}.prefab";
        }
        return path;
    }

    public static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}

#region Steps
public sealed class AssignDataStep : ILevelBuildStep
{
    public string Name => "Level data";

    public IEnumerable<string> Plan(BuildData data)
    {
        yield return $"Level data: {(data.Workbench.source != null ? data.Workbench.source.name : "none")} ({data.Workbench.source?.rows} rows)";
    }

    public void Apply(BuildContext ctx)
    {
        ctx.LevelSO.FindProperty("levelData").objectReferenceValue = ctx.Workbench.source;
        ctx.LevelSO.FindProperty("checkpointBottomMargin").floatValue = ctx.Workbench.checkpointBottomMargin;
        ctx.LevelSO.FindProperty("checkpointTopMargin").floatValue = ctx.Workbench.checkpointTopMargin;
        ctx.LevelSO.ApplyModifiedPropertiesWithoutUndo();
    }
}

public sealed class MarkersStep : ILevelBuildStep
{
    public string Name => "Markers";

    public IEnumerable<string> Plan(BuildData data)
    {
        var m = data.Markers;
        yield return m.Valid
            ? $"Markers: bottom row {m.BottomRow} (y {data.BottomMarkerY:F1}), top row {m.TopRow} (y {data.TopMarkerY:F1})"
            : "Markers: none, the drawing has no bush";
    }

    public void Apply(BuildContext ctx)
    {
        var m = ctx.Data.Markers;
        if (!m.Valid) return;

        Transform bottom = ctx.Level.BottomMarker, top = ctx.Level.TopMarker;
        bottom.position = new Vector3(ctx.Data.CellCenter(new Vector2Int(m.BottomColumn, 0)).x, ctx.Data.BottomMarkerY, bottom.position.z);
        top.position = new Vector3(ctx.Data.CellCenter(new Vector2Int(m.TopColumn, 0)).x, ctx.Data.TopMarkerY, top.position.z);
    }
}

public sealed class EndWallStep : ILevelBuildStep
{
    public string Name => "End wall";

    public IEnumerable<string> Plan(BuildData data)
    {
        var p = data.EndWallPlacement();
        Vector2 c = data.EndWallCenter();
        yield return p.HasValue
            ? $"End wall: placed at ({c.x:F2}, {c.y:F2})"
            : $"End wall: not placed, default near the top at y {c.y:F1}";
    }

    public void Apply(BuildContext ctx)
    {
        Transform wall = ctx.Level.LevelCheckpoint.transform;
        Vector2 center = ctx.Data.EndWallCenter() - ctx.Data.EndWallColliderCenter;
        wall.position = new Vector3(center.x, center.y, wall.position.z);
    }
}

public sealed class WallsStep : ILevelBuildStep
{
    public string Name => "Walls";

    private static IEnumerable<WallPlacement> Walls(BuildData data) =>
        data.Workbench.placements.Where(p =>
        {
            var kind = data.Workbench.catalog != null ? data.Workbench.catalog.Find(p.kindId) : null;
            return p.prefab != null && (kind == null || !kind.isEndWall);
        });

    public IEnumerable<string> Plan(BuildData data)
    {
        var groups = Walls(data).GroupBy(p => p.kindId).Select(g => $"{g.Count()} {g.Key}").ToList();
        yield return groups.Count == 0 ? "Walls: none placed" : "Walls: " + string.Join(", ", groups);

        var catalog = data.Workbench.catalog;
        int mirrored = Walls(data).Count(p => p.flipped && catalog != null && catalog.RotationFor(p.kindId, p.prefab) == WallRotation.MirrorY180);
        int quarter = Walls(data).Count(p => p.flipped && catalog != null && catalog.RotationFor(p.kindId, p.prefab) == WallRotation.RotateZ90);
        if (mirrored > 0) yield return $"Mirrored walls (rotated 180 degrees around Y): {mirrored}";
        if (quarter > 0) yield return $"Turned walls (rotated 90 degrees around Z): {quarter}";
        int reversed = Walls(data).Count(p => p.reversed && WallMotion.IsMover(p.prefab));
        if (reversed > 0) yield return $"Moving walls set to the reverse direction: {reversed}";
    }

    public void Apply(BuildContext ctx)
    {
        Transform parent = ctx.Root.transform.Find("Walls");
        if (parent == null)
        {
            parent = new GameObject("Walls").transform;
            parent.SetParent(ctx.Root.transform, false);
        }

        BaseWall lowest = null;
        float lowestY = float.MaxValue;

        foreach (var p in Walls(ctx.Data).OrderBy(p => p.Center(ctx.Data.CellSize).y).ThenBy(p => p.Center(ctx.Data.CellSize).x))
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p.prefab, parent);
            // the wall's own turn (mirror or quarter turn, depending on the variant) is applied on top of
            // the prefab's rotation, and the position is corrected so the wall's middle stays where it was placed
            var rotation = ctx.Workbench.catalog != null ? ctx.Workbench.catalog.RotationFor(p.kindId, p.prefab) : WallRotation.None;
            bool turned = p.flipped && rotation != WallRotation.None;

            Vector2 pos = ctx.Data.PlacementCenter(p) - WallBounds.CenterOffset(p, rotation);
            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(p.Stretch.x, p.Stretch.y, 1f));
            go.transform.position = new Vector3(pos.x, pos.y, p.prefab.transform.position.z);
            if (turned) go.transform.rotation = WallBounds.TurnRotation(rotation, true) * p.prefab.transform.rotation;

            // a moving wall placed reversed starts at the far end of its path
            if (p.reversed)
            {
                foreach (var mover in go.GetComponentsInChildren<IReversibleMover>(true))
                {
                    mover.Reversed = true;
                    if (mover is Component component) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                }
            }

            var kind = ctx.Workbench.catalog != null ? ctx.Workbench.catalog.Find(p.kindId) : null;
            var wall = go.GetComponentInChildren<BaseWall>();
            if (wall != null && (kind == null || kind.simple) && pos.y < lowestY)
            {
                lowestY = pos.y;
                lowest = wall;
            }
        }

        // the checkpoint-skip rule needs to know the first wall of the level
        if (lowest != null)
        {
            ctx.LevelSO.FindProperty("firstWall").objectReferenceValue = lowest;
            ctx.LevelSO.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

public sealed class ScoreCheckpointsStep : ILevelBuildStep
{
    public string Name => "Score checkpoints";

    public IEnumerable<string> Plan(BuildData data)
    {
        var wb = data.Workbench;
        int count = wb.levelTemplate != null && wb.levelTemplate.TryGetComponent(out Level level)
            ? LevelCheckpointPlacer.FindScoreCheckpoints(level).Length
            : 0;
        float[] h = CheckpointSpacing.Heights(data.BottomMarkerY, data.EndWallRootY, wb.checkpointBottomMargin, wb.checkpointTopMargin, count);
        yield return count == 0
            ? "Score checkpoints: the template has none"
            : $"Score checkpoints: {count}, y {h[0]:F1} to {h[count - 1]:F1} (margins {wb.checkpointBottomMargin:F1} / {wb.checkpointTopMargin:F1}), centered on the shaft";
    }

    public void Apply(BuildContext ctx)
    {
        Checkpoint[] triggers = LevelCheckpointPlacer.Distribute(ctx.Level, false);
        foreach (var c in triggers)
        {
            Transform t = c.transform;
            int row = Mathf.FloorToInt((t.position.y + ctx.Data.Offset.y) / ctx.Data.CellSize.y);
            t.position = new Vector3(ctx.Data.ShaftCenterX(row), t.position.y, t.position.z);
        }
    }
}

public sealed class CameraCheckpointsStep : ILevelBuildStep
{
    public string Name => "Camera checkpoints";

    private static CheckPointCamera[] Leaves(Level level) =>
        level.GetComponentsInChildren<CheckPointCamera>(true)
            .Where(c => c.GetComponentsInChildren<CheckPointCamera>(true).Length == 1)
            .ToArray();

    public IEnumerable<string> Plan(BuildData data)
    {
        var wb = data.Workbench;
        if (!wb.includeCameraCheckpoints)
        {
            yield return "Camera checkpoints: left as in the template";
            yield break;
        }

        int slots = wb.levelTemplate != null && wb.levelTemplate.TryGetComponent(out Level level) ? Leaves(level).Length : 0;
        int suggested = ShaftAnalyzer.Suggest(data.Profile, wb.cameraSettings).Count;
        int used = Mathf.Min(slots, suggested);
        yield return $"Camera checkpoints: {used} placed from suggestions, {slots - used} unused ones switched off" +
                     (suggested > slots ? $" ({suggested - slots} suggestions dropped, the template has {slots} slots)" : "");
    }

    public void Apply(BuildContext ctx)
    {
        var wb = ctx.Workbench;
        if (!wb.includeCameraCheckpoints) return;

        var suggestions = ShaftAnalyzer.Suggest(ctx.Data.Profile, wb.cameraSettings);
        var slots = Leaves(ctx.Level);
        Vector2 cs = ctx.Data.CellSize;

        for (int i = 0; i < slots.Length; i++)
        {
            if (i >= suggestions.Count)
            {
                slots[i].gameObject.SetActive(false);
                continue;
            }

            var s = suggestions[i];
            slots[i].transform.position = new Vector3(s.centerX * cs.x - ctx.Data.Offset.x, s.centerY * cs.y - ctx.Data.Offset.y, slots[i].transform.position.z);

            var so = new SerializedObject(slots[i]);
            so.FindProperty("halfWidthXPos").floatValue = s.halfWidth * cs.x;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endregion
