using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Bush extent of one board row. Cell j spans x in [j, j+1].</summary>
public readonly struct ShaftRow
{
    public readonly int Row;
    public readonly bool HasBush;
    public readonly int MinColumn;
    public readonly int MaxColumn;

    public ShaftRow(int row, bool hasBush, int minColumn, int maxColumn)
    {
        Row = row;
        HasBush = hasBush;
        MinColumn = minColumn;
        MaxColumn = maxColumn;
    }

    public float Center => (MinColumn + MaxColumn + 1) * 0.5f;
    public float Width => MaxColumn - MinColumn + 1;
}

public readonly struct LevelMarkers
{
    public readonly bool Valid;
    public readonly int BottomColumn, BottomRow, TopColumn, TopRow;

    public LevelMarkers(bool valid, int bottomColumn, int bottomRow, int topColumn, int topRow)
    {
        Valid = valid;
        BottomColumn = bottomColumn;
        BottomRow = bottomRow;
        TopColumn = topColumn;
        TopRow = topRow;
    }
}

[Serializable]
public struct CameraSuggestion
{
    public int row;
    public float centerX;   // cell units
    public float centerY;   // cell units
    public float halfWidth; // cell units
    public string reason;
}

[Serializable]
public struct SuggestSettings
{
    [Tooltip("A new camera checkpoint is proposed when the shaft centre moves this many cells.")]
    public float centerShiftCells;
    [Tooltip("...or when the shaft width changes this many cells.")]
    public float widthChangeCells;
    [Tooltip("Minimum rows between two suggestions.")]
    public int minRowsBetween;
    [Tooltip("Extra cells added to each side of the box.")]
    public float marginCells;
    [Tooltip("Half width of the box as a share of half the shaft width.")]
    public float halfWidthScale;

    public static SuggestSettings Default => new SuggestSettings
    {
        centerShiftCells = 3f,
        widthChangeCells = 4f,
        minRowsBetween = 6,
        marginCells = 0f,
        halfWidthScale = 1f
    };
}

/// <summary>
/// Reads a LevelData board (read-only) and proposes camera checkpoints from the bush shape.
/// Row 0 is the bottom, cell type G is bush.
/// </summary>
public static class ShaftAnalyzer
{
    public static ShaftRow[] Profile(LevelData data)
    {
        if (data == null || data.board == null || data.rows <= 0 || data.columns <= 0)
            return Array.Empty<ShaftRow>();

        var rows = new ShaftRow[data.rows];
        for (int i = 0; i < data.rows; i++)
        {
            int min = int.MaxValue, max = int.MinValue;
            var cells = data.board[i]?.column;
            if (cells != null)
            {
                for (int j = 0; j < cells.Length; j++)
                {
                    if (cells[j].type != LevelData.WallType.G) continue;
                    if (j < min) min = j;
                    if (j > max) max = j;
                }
            }
            rows[i] = max < min ? new ShaftRow(i, false, 0, 0) : new ShaftRow(i, true, min, max);
        }
        return rows;
    }

    /// <summary>
    /// The same top/bottom connector cells LevelData.CalculateMarkers works out, computed
    /// without modifying the asset. Top row is one above the highest bush row.
    /// </summary>
    public static LevelMarkers Markers(LevelData data)
    {
        int bottomRow = -1, bottomColumn = -1, topRow = -1, topColumn = -1;
        if (data == null || data.board == null) return default;

        for (int i = 0; i < data.rows && bottomRow == -1; i++)
        {
            for (int j = 0; j < data.columns; j++)
            {
                if (data.board[i].column[j].type != LevelData.WallType.G) continue;
                bottomRow = i;
                bottomColumn = j;
                break;
            }
        }

        for (int i = data.rows - 1; i >= 0 && topRow == -1; i--)
        {
            for (int j = 0; j < data.columns; j++)
            {
                if (data.board[i].column[j].type != LevelData.WallType.G) continue;
                topRow = i + 1;
                topColumn = j;
                break;
            }
        }

        return new LevelMarkers(bottomRow >= 0, bottomColumn, bottomRow, topColumn, topRow);
    }

    public static List<CameraSuggestion> Suggest(ShaftRow[] profile, SuggestSettings settings)
    {
        var result = new List<CameraSuggestion>();

        bool haveReference = false;
        float refCenter = 0f, refWidth = 0f;
        int lastRow = int.MinValue;

        foreach (ShaftRow row in profile)
        {
            if (!row.HasBush) continue;

            if (!haveReference)
            {
                haveReference = true;
                Add(result, row, settings, "start");
                refCenter = row.Center;
                refWidth = row.Width;
                lastRow = row.Row;
                continue;
            }

            if (row.Row - lastRow < settings.minRowsBetween) continue;

            bool moved = Mathf.Abs(row.Center - refCenter) >= settings.centerShiftCells;
            bool resized = Mathf.Abs(row.Width - refWidth) >= settings.widthChangeCells;
            if (!moved && !resized) continue;

            Add(result, row, settings, moved && resized ? "shifted and resized" : moved ? "shifted" : "resized");
            refCenter = row.Center;
            refWidth = row.Width;
            lastRow = row.Row;
        }

        AddLevelEnd(result, profile, settings);
        return result;
    }

    // the level's last camera checkpoint always sits at its end, no matter what the settings found above
    private static void AddLevelEnd(List<CameraSuggestion> result, ShaftRow[] profile, SuggestSettings settings)
    {
        ShaftRow? last = null;
        foreach (ShaftRow row in profile)
            if (row.HasBush) last = row;
        if (last == null) return;

        if (result.Count > 0 && result[result.Count - 1].row == last.Value.Row) return; // already there
        Add(result, last.Value, settings, "level end");
    }

    private static void Add(List<CameraSuggestion> list, ShaftRow row, SuggestSettings s, string reason)
    {
        list.Add(new CameraSuggestion
        {
            row = row.Row,
            centerX = row.Center,
            centerY = row.Row + 0.5f,
            halfWidth = row.Width * 0.5f * s.halfWidthScale + s.marginCells,
            reason = reason
        });
    }
}
