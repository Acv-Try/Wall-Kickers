using UnityEngine;

/// <summary>
/// Where the player ends up after a landing. Pure functions of bounds and sizes, no rigidbody.
/// </summary>
public static class LandingGeometry
{
    /// <summary>How far the hanging player overlaps the wall's side, so the two stay in contact.</summary>
    public const float HangOverlap = 0.01f;

    /// <summary>
    /// The player cannot stand on a wall. After landing on its top it slides off to the given side
    /// and hangs there, just under the top edge. The path goes sideways first (to via) and then
    /// down (to target), so the player never passes through the wall's corner.
    /// </summary>
    public static void HangOnWallSide(Bounds wall, sbyte side, float playerHalfWidth, float currentY, float hangOffset,
        out Vector2 via, out Vector2 target)
    {
        float hangX = wall.center.x + side * (wall.extents.x + playerHalfWidth - HangOverlap);
        float hangY = wall.max.y - hangOffset;
        via = new Vector2(hangX, currentY);
        target = new Vector2(hangX, hangY);
    }

    /// <summary>
    /// True when the player is next to the wall on the given side of it (-1 left, 1 right): its
    /// middle is past that face and the two share some height.
    /// </summary>
    public static bool IsBesideWall(Bounds player, Bounds wall, sbyte side)
    {
        bool pastFace = (player.center.x - wall.center.x) * side >= wall.extents.x;
        bool sharesHeight = player.max.y > wall.min.y && player.min.y < wall.max.y;
        return pastFace && sharesHeight;
    }

    /// <summary>Standing on the top of a floor at the given x.</summary>
    public static Vector2 StandOnFloor(Bounds floor, float playerX, float playerHalfHeight) =>
        new Vector2(playerX, floor.max.y + playerHalfHeight);

    /// <summary>
    /// A side hit lifts the player onto the floor's top edge, kept a little inside the floor's
    /// ends so it does not hang over them.
    /// </summary>
    public static Vector2 LiftOntoFloorEdge(Bounds floor, float playerX, float playerHalfWidth, float playerHalfHeight, float edgeNudgeRatio)
    {
        float edgeMargin = playerHalfWidth * edgeNudgeRatio;
        float clampedX = Mathf.Clamp(playerX, floor.min.x + edgeMargin, floor.max.x - edgeMargin);
        return StandOnFloor(floor, clampedX, playerHalfHeight);
    }

    /// <summary>
    /// True when the player sits right on top of the floor: it overlaps the floor's width and its
    /// bottom is at or above the floor's top, within the padding.
    /// </summary>
    public static bool IsStandingOn(Bounds player, Bounds floor, float padding)
    {
        bool horizontalOverlap = player.max.x > floor.min.x && player.min.x < floor.max.x;
        bool nearFloorTop = player.min.y >= floor.max.y - padding;
        return horizontalOverlap && nearFloorTop;
    }
}
