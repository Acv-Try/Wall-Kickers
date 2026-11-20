using System.Collections.Generic;
using UnityEngine;

/// <summary>What the workbench needs to know about a moving wall: whether a prefab moves, and in words which way.</summary>
public static class WallMotion
{
    // a path counts as running along an axis when at least this share of its length is along that axis
    private const float AxisShare = 0.25f;

    public static bool IsMover(GameObject prefab) =>
        prefab != null && prefab.GetComponentInChildren<IReversibleMover>(true) != null;

    /// <summary>
    /// How the wall moves once placed, for example "Left → Right" or "Down-Left → Up-Right".
    /// The wall's turn is taken into account: a mirrored wall runs the other way sideways.
    /// </summary>
    public static string Describe(GameObject prefab, WallRotation rotation, bool turned, bool reversed)
    {
        var mover = prefab != null ? prefab.GetComponentInChildren<IReversibleMover>(true) : null;
        if (mover == null) return "";

        Vector2 direction = WallBounds.Turn(mover.TravelDirection, rotation, turned);
        if (reversed) direction = -direction;
        if (direction.sqrMagnitude < 0.0001f) return "no path";

        float length = direction.magnitude;
        bool sideways = Mathf.Abs(direction.x) >= AxisShare * length;
        bool vertical = Mathf.Abs(direction.y) >= AxisShare * length;

        string from = Join(vertical ? (direction.y > 0f ? "Down" : "Up") : null, sideways ? (direction.x > 0f ? "Left" : "Right") : null);
        string to = Join(vertical ? (direction.y > 0f ? "Up" : "Down") : null, sideways ? (direction.x > 0f ? "Right" : "Left") : null);
        return from + " → " + to;
    }

    /// <summary>
    /// The route of a moving wall relative to the wall's root, in the order the wall travels it
    /// (so the first point is where it starts). Empty for a wall that does not move.
    /// </summary>
    public static List<Vector2> Route(GameObject prefab, bool reversed)
    {
        var route = new List<Vector2>();
        var mover = prefab != null ? prefab.GetComponentInChildren<IReversibleMover>(true) : null;
        if (mover == null) return route;

        mover.GetPath(route);
        Vector2 root = prefab.transform.position;
        for (int i = 0; i < route.Count; i++) route[i] -= root;
        if (reversed) route.Reverse();
        return route;
    }

    private static string Join(string vertical, string horizontal) =>
        vertical != null && horizontal != null ? vertical + "-" + horizontal : vertical ?? horizontal;
}
