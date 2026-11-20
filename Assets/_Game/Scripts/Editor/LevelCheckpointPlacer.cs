using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Adds a "Distribute Score Checkpoints" button to Level and previews the result in the
/// scene view. Only the Y position of each score checkpoint is changed; X and trigger size
/// stay as you set them.
/// </summary>
[CustomEditor(typeof(Level))]
public class LevelCheckpointPlacer : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        if (GUILayout.Button("Distribute Score Checkpoints"))
            Distribute((Level)target, true);
    }

    /// <summary>
    /// The real score triggers: leaf Checkpoint objects that are not part of the end wall.
    /// A level also holds a container Checkpoint on the group and one inside the end wall.
    /// </summary>
    public static Checkpoint[] FindScoreCheckpoints(Level level)
    {
        return level.GetComponentsInChildren<Checkpoint>(true)
            .Where(c => c.GetComponentInParent<CheckpointWall>(true) == null)
            .Where(c => c.GetComponentsInChildren<Checkpoint>(true).Length == 1)
            .OrderBy(c => c.transform.position.y)
            .ToArray();
    }

    public static bool TryGetRange(Level level, out float bottom, out float top)
    {
        bottom = top = 0f;
        if (level.BottomMarker == null) return false;

        bottom = level.BottomMarker.position.y;
        // the end wall is the last checkpoint, so it defines the top of the range
        if (level.LevelCheckpoint != null) top = level.LevelCheckpoint.transform.position.y;
        else if (level.TopMarker != null) top = level.TopMarker.position.y;
        else return false;

        return top > bottom;
    }

    /// <summary>Spreads the score checkpoints evenly in Y. Returns them, lowest first.</summary>
    public static Checkpoint[] Distribute(Level level, bool recordUndo)
    {
        if (!TryGetRange(level, out float bottom, out float top))
        {
            Debug.LogError("Level needs a bottom marker and an end wall or top marker above it.", level);
            return new Checkpoint[0];
        }

        Checkpoint[] triggers = FindScoreCheckpoints(level);

        if (triggers.Length != level.CountPointsPerLevel)
            Debug.LogWarning($"Level expects {level.CountPointsPerLevel} score checkpoints but found {triggers.Length}.", level);

        float[] heights = CheckpointSpacing.Heights(
            bottom, top, level.CheckpointBottomMargin, level.CheckpointTopMargin, triggers.Length);

        if (recordUndo) Undo.SetCurrentGroupName("Distribute Score Checkpoints");
        for (int i = 0; i < triggers.Length; i++)
        {
            Transform t = triggers[i].transform;
            if (recordUndo) Undo.RecordObject(t, "Distribute Score Checkpoints");
            t.position = new Vector3(t.position.x, heights[i], t.position.z);
        }
        return triggers;
    }

    [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
    private static void DrawPreview(Level level, GizmoType type)
    {
        if (!TryGetRange(level, out float bottom, out float top)) return;

        int count = FindScoreCheckpoints(level).Length;
        float[] heights = CheckpointSpacing.Heights(
            bottom, top, level.CheckpointBottomMargin, level.CheckpointTopMargin, count);

        float x = level.transform.position.x;
        Gizmos.color = Color.yellow;
        foreach (float y in heights)
            Gizmos.DrawLine(new Vector3(x - 2f, y, 0f), new Vector3(x + 2f, y, 0f));

        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(x - 3f, bottom, 0f), new Vector3(x + 3f, bottom, 0f));
        Gizmos.DrawLine(new Vector3(x - 3f, top, 0f), new Vector3(x + 3f, top, 0f));
    }
}
