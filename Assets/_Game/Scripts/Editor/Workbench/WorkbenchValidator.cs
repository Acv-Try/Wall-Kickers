using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public enum Severity { Info, Warning, Error }

public readonly struct ValidationMessage
{
    public readonly Severity Severity;
    public readonly string Text;
    /// <summary>The placement this message is about, or -1.</summary>
    public readonly int PlacementIndex;

    public ValidationMessage(Severity severity, string text, int placementIndex = -1)
    {
        Severity = severity;
        Text = text;
        PlacementIndex = placementIndex;
    }
}

/// <summary>Checks a workbench before it is turned into a prefab. Read-only.</summary>
public static class WorkbenchValidator
{
    private static readonly Vector2 DefaultPlayerHalf = new Vector2(0.475f, 0.425f);

    private delegate void AddMessage(Severity severity, string text, int placementIndex = -1);

    public static List<ValidationMessage> Validate(LevelWorkbench wb)
    {
        var list = new List<ValidationMessage>();
        void Add(Severity s, string t, int placement = -1) => list.Add(new ValidationMessage(s, t, placement));

        if (wb.source == null) { Add(Severity.Error, "Assign a LevelData as the source."); return list; }
        if (wb.catalog == null) Add(Severity.Error, "Assign a wall catalog.");
        if (wb.levelTemplate == null) { Add(Severity.Error, "Assign the level template prefab."); return list; }

        CheckTemplate(wb, Add);
        CheckBoard(wb, Add);
        if (wb.catalog != null) CheckPlacements(wb, Add);

        float usable = ShaftHeightForCheckpoints(wb);
        if (usable <= 0f) Add(Severity.Error, "The checkpoint margins leave no room between the bottom marker and the end wall.");

        if (!list.Any(m => m.Severity == Severity.Error))
            Add(Severity.Info, "No blocking problems.");
        return list;
    }

    private static float ShaftHeightForCheckpoints(LevelWorkbench wb)
    {
        var data = BuildData.Create(wb);
        if (!data.Markers.Valid) return 0f;
        return data.EndWallRootY - data.BottomMarkerY - wb.checkpointBottomMargin - wb.checkpointTopMargin;
    }

    private static void CheckTemplate(LevelWorkbench wb, AddMessage add)
    {
        if (!wb.levelTemplate.TryGetComponent(out Level level))
        {
            add(Severity.Error, "The template has no Level component.");
            return;
        }

        int count = LevelCheckpointPlacer.FindScoreCheckpoints(level).Length;
        if (count != level.CountPointsPerLevel)
            add(Severity.Warning, $"The template has {count} score checkpoints but Level expects {level.CountPointsPerLevel}.", -1);
        if (level.LevelCheckpoint == null) add(Severity.Error, "The template has no end wall assigned.");
        if (level.BottomMarker == null || level.TopMarker == null) add(Severity.Error, "The template is missing a marker.");
    }

    private static void CheckBoard(LevelWorkbench wb, AddMessage add)
    {
        var markers = ShaftAnalyzer.Markers(wb.source);
        if (!markers.Valid)
        {
            add(Severity.Error, "The drawing has no bush cells.");
            return;
        }

        var d = wb.source;
        if (d.bottomMarkerRow != markers.BottomRow || d.bottomMarkerColumn != markers.BottomColumn ||
            d.topMarkerRow != markers.TopRow || d.topMarkerColumn != markers.TopColumn)
        {
            add(Severity.Warning,
                $"LevelData's stored markers (bottom {d.bottomMarkerColumn},{d.bottomMarkerRow} / top {d.topMarkerColumn},{d.topMarkerRow}) " +
                $"do not match the drawing ({markers.BottomColumn},{markers.BottomRow} / {markers.TopColumn},{markers.TopRow}). " +
                "The prefab uses the drawing, but levels stack with the stored values, so press Recalculate Markers on the LevelData.");
        }
    }

    private static Rect WallRect(LevelWorkbench wb, WallPlacement p)
    {
        var rotation = wb.catalog != null ? wb.catalog.RotationFor(p.kindId, p.prefab) : WallRotation.None;
        Vector2 size = WallBounds.Size(p, rotation); // a quarter turn swaps width and height
        Vector2 center = p.Center(wb.cellSize);
        return new Rect(center - size * 0.5f, size);
    }

    /// <summary>
    /// True when the middle of a wall is off the drawn board (the board spans 0 to columns and 0 to rows, in cells).
    /// The end wall may stand just off an edge, as the template's own does: it counts as outside only beyond one cell.
    /// </summary>
    public static bool IsOutsideBoard(LevelWorkbench wb, WallPlacement p)
    {
        if (wb.catalog != null && wb.catalog.Find(p.kindId) is WallKind kind && kind.isEndWall)
        {
            Vector2 board = Vector2.Scale(new Vector2(wb.source.columns, wb.source.rows), wb.cellSize);
            return !WallRect(wb, p).Overlaps(new Rect(-wb.cellSize, board + wb.cellSize * 2f));
        }

        Vector2 middle = p.Center(wb.cellSize);
        return middle.x < 0f || middle.y < 0f || middle.x > wb.source.columns * wb.cellSize.x || middle.y > wb.source.rows * wb.cellSize.y;
    }

    // "#1 DefaultWall (Wood wall)": the number is the wall's place in the workbench list
    private static string Name(int index, WallPlacement p) =>
        $"#{index + 1} {(p.prefab != null ? p.prefab.name : "?")} ({p.kindId})";

    private static string OutsideReason(LevelWorkbench wb, WallPlacement p)
    {
        Vector2 c = p.Center(wb.cellSize);
        float x = c.x / wb.cellSize.x, y = c.y / wb.cellSize.y;
        int cols = wb.source.columns, rows = wb.source.rows;
        var parts = new List<string>();
        if (y > rows) parts.Add($"{y - rows:F1} cells above the top");
        if (y < 0f) parts.Add($"{-y:F1} cells below the bottom");
        if (x > cols) parts.Add($"{x - cols:F1} cells right of the right edge");
        if (x < 0f) parts.Add($"{-x:F1} cells left of the left edge");
        return string.Join(" and ", parts);
    }

    /// <summary>A placement's middle in cell units, for messages.</summary>
    private static string Spot(LevelWorkbench wb, WallPlacement p)
    {
        Vector2 c = p.Center(wb.cellSize);
        return $"({c.x / wb.cellSize.x:F1}, {c.y / wb.cellSize.y:F1})";
    }

    private static void CheckPlacements(LevelWorkbench wb, AddMessage add)
    {
        var walls = new List<(WallPlacement p, WallKind kind, Rect rect, int index)>();
        int endWalls = 0;

        for (int index = 0; index < wb.placements.Count; index++)
        {
            var p = wb.placements[index];
            var kind = wb.catalog.Find(p.kindId);
            if (p.prefab == null || kind == null)
            {
                add(Severity.Warning, $"{Name(index, p)} at {Spot(wb, p)} has a missing prefab or kind and will be skipped.", index);
                continue;
            }
            if (IsOutsideBoard(wb, p))
            {
                string how = p.free ? "placed freely" : $"an old tile placement (cell {p.cell.x}, {p.cell.y})";
                add(Severity.Error,
                    $"{Name(index, p)}: its middle is at {Spot(wb, p)} in cells, {OutsideReason(wb, p)} of the {wb.source.columns}x{wb.source.rows} board. " +
                    $"It is {how}, and the grid did not show it. Press Show to find it, then move it inside or delete it.", index);
            }
            if (kind.isEndWall) { endWalls++; }
            walls.Add((p, kind, WallRect(wb, p), index));
        }

        if (endWalls > 1) add(Severity.Warning, "More than one end wall is placed. The last one is used.", -1);
        if (endWalls == 0) add(Severity.Info, "No end wall placed, the template's end wall goes near the top.", -1);
        if (walls.Count(w => !w.kind.isEndWall) == 0) add(Severity.Warning, "No walls placed yet.", -1);

        for (int i = 0; i < walls.Count; i++)
        for (int j = i + 1; j < walls.Count; j++)
        {
            Rect a = walls[i].rect, b = walls[j].rect;
            if (!a.Overlaps(b)) continue;
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            if (w * h > 0.02f)
                add(Severity.Warning, $"{Name(walls[i].index, walls[i].p)} at {Spot(wb, walls[i].p)} overlaps {Name(walls[j].index, walls[j].p)} at {Spot(wb, walls[j].p)}.", walls[i].index);
        }

        CheckReachability(wb, walls, add);
    }

    private static void CheckReachability(LevelWorkbench wb, List<(WallPlacement p, WallKind kind, Rect rect, int index)> walls, AddMessage add)
    {
        if (walls.Count(w => !w.kind.isEndWall) < 2) return;

        var data = BuildData.Create(wb);
        var boxes = new List<JumpReachability.Box>();
        var indexOf = new List<int>();
        int endIndex = -1;
        foreach (var w in walls)
        {
            if (w.kind.isEndWall) endIndex = boxes.Count;
            boxes.Add(new JumpReachability.Box { rect = w.rect, simple = w.kind.simple || w.kind.isEndWall, label = $"{Name(w.index, w.p)} {Spot(wb, w.p)}" });
            indexOf.Add(w.index);
        }

        // without a placed end wall, test against the default one
        if (endIndex < 0)
        {
            Vector2 c = data.EndWallCenter() + data.Offset;
            boxes.Add(new JumpReachability.Box { rect = new Rect(c - Vector2.one * 0.5f, Vector2.one), simple = true, label = "end wall (default position)" });
            indexOf.Add(-1);
            endIndex = boxes.Count - 1;
        }

        var reach = JumpReachability.Compute(boxes, LoadConfig(), LoadPlayerHalf());

        // start from the lowest simple wall and from every wall with its own mechanic
        var seen = new bool[boxes.Count];
        var queue = new Queue<int>();
        int lowest = -1;
        for (int i = 0; i < boxes.Count; i++)
        {
            if (i == endIndex) continue;
            if (!boxes[i].simple) { seen[i] = true; queue.Enqueue(i); }
            else if (lowest < 0 || boxes[i].rect.y < boxes[lowest].rect.y) lowest = i;
        }
        if (lowest >= 0) { seen[lowest] = true; queue.Enqueue(lowest); }

        while (queue.Count > 0)
        {
            int a = queue.Dequeue();
            for (int b = 0; b < boxes.Count; b++)
                if (reach[a][b] && !seen[b]) { seen[b] = true; queue.Enqueue(b); }
        }

        for (int i = 0; i < boxes.Count; i++)
        {
            if (seen[i]) continue;
            add(Severity.Warning,
                i == endIndex
                    ? "The end wall may not be reachable by any simulated jump chain, so the level may not be finishable."
                    : $"{boxes[i].label} may not be reachable by any simulated jump chain.", indexOf[i]);
        }
        add(Severity.Info, "Reachability is approximate: it ignores the bush, hazards and moving parts.", -1);
    }

    private static PlayerMovementConfig LoadConfig()
    {
        string guid = AssetDatabase.FindAssets("t:PlayerMovementConfig").FirstOrDefault();
        var config = guid != null ? AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(AssetDatabase.GUIDToAssetPath(guid)) : null;
        return config != null ? config : ScriptableObject.CreateInstance<PlayerMovementConfig>();
    }

    private static Vector2 LoadPlayerHalf()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab");
        if (prefab != null && prefab.TryGetComponent(out BoxCollider2D box))
            return Vector2.Scale(box.size, prefab.transform.localScale) * 0.5f;
        return DefaultPlayerHalf;
    }
}
