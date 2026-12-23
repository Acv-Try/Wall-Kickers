using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One wall in the workbench. New walls are placed freely: position is the middle of the wall
/// in board units (cells times cell size). Older placements stored a tile and keep working.
/// </summary>
[Serializable]
public struct WallPlacement
{
    [Tooltip("Legacy tile placement. Only used when Free is off.")]
    public Vector2Int cell;
    public Vector2 position;
    public bool free;
    [Tooltip("Rotated 180 degrees around Y, a left/right mirror. Only for kinds that allow it.")]
    public bool flipped;
    [Tooltip("A moving wall starts at the far end of its path and moves the other way. Only for moving walls.")]
    public bool reversed;
    [Tooltip("Size multiplier on the prefab's own scale, per axis. Zero means the prefab's size.")]
    public Vector2 stretch;
    public string kindId;
    public GameObject prefab;

    /// <summary>The size multiplier to use: 1 on every axis that was never set.</summary>
    public Vector2 Stretch => new Vector2(stretch.x > 0f ? stretch.x : 1f, stretch.y > 0f ? stretch.y : 1f);

    /// <summary>Middle of the wall in board units, before the level's spawn offset.</summary>
    public Vector2 Center(Vector2 cellSize) =>
        free ? position : new Vector2((cell.x + 0.5f) * cellSize.x, (cell.y + 0.5f) * cellSize.y);

    public static WallPlacement Free(Vector2 position, string kindId, GameObject prefab, bool flipped = false, bool reversed = false) =>
        new WallPlacement { position = position, free = true, flipped = flipped, reversed = reversed, kindId = kindId, prefab = prefab };
}

/// <summary>
/// Everything needed to build one level prefab: the bush drawing (read-only), where walls go,
/// checkpoint settings and the output name. It never modifies the source LevelData.
/// </summary>
[CreateAssetMenu(fileName = "LevelWorkbench", menuName = "Data/Level Workbench")]
public class LevelWorkbench : ScriptableObject
{
    [Header("Inputs")]
    [Tooltip("Read-only. The bush drawing this level is built from.")]
    public LevelData source;
    public WallCatalog catalog;
    [Tooltip("The level prefab every new level starts from.")]
    public GameObject levelTemplate;
    [Tooltip("World units per board cell.")]
    public Vector2 cellSize = Vector2.one;

    [Header("Walls")]
    public List<WallPlacement> placements = new List<WallPlacement>();

    [Header("Checkpoints")]
    public float checkpointBottomMargin = 1f;
    public float checkpointTopMargin = 1f;
    public bool includeCameraCheckpoints = true;
    public SuggestSettings cameraSettings = SuggestSettings.Default;

    [Header("Output")]
    [Tooltip("Leave empty to use the next free Level_N.")]
    public string levelName = "";
    public string outputFolder = "Assets/_Game/Prefabs/Level/Levels";
    [Tooltip("Replace the prefab if the name exists. Hand edits in it are lost. Off creates a numbered copy.")]
    public bool overwrite;

    [Header("Reference screenshot")]
    public Texture2D screenshot;
    [Tooltip("Orthographic size of the game camera the screenshot was taken with.")]
    public float orthographicSize = 12f;
    public float screenshotScale = 1f;
    public Vector2 screenshotOffset;
    [Range(0f, 1f)] public float screenshotAlpha = 0.5f;

    private void Reset() => cameraSettings = SuggestSettings.Default;
}
