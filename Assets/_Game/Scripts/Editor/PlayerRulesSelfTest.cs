using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Checks the player's landing rules, landing geometry and jump state without running the game.
/// The expected values are the old PlayerController's own thresholds and formulas, written out again
/// here, so a change that alters the feel of landing shows up as a FAIL. Run it after touching them.
/// </summary>
public static class PlayerRulesSelfTest
{
    private static int failures;
    private static int checks;
    private static StringBuilder log;

    [MenuItem("Tools/Player/Run Landing Rules Self Test")]
    public static void Run()
    {
        failures = 0;
        checks = 0;
        log = new StringBuilder("[Player rules self test]\n");

        EnterRules();
        StayAndExitRules();
        Geometry();
        JumpStateCases();

        log.AppendLine(failures == 0 ? $"ALL {checks} CHECKS PASSED" : $"{failures} OF {checks} CHECKS FAILED");
        if (failures == 0) Debug.Log(log.ToString()); else Debug.LogError(log.ToString());
    }

    private static void Check(string name, bool ok)
    {
        checks++;
        if (!ok) { failures++; log.AppendLine("FAIL: " + name); }
    }

    private static void EnterRules()
    {
        const PlayerSurface none = PlayerSurface.None;

        // a wall hit from the side or from above is landed on
        Check("wall, side contact lands", LandingRules.OnEnter(ContactKind.Wall, 0f, false, none, false) == LandingVerdict.LandOnWall);
        Check("wall, top contact lands", LandingRules.OnEnter(ContactKind.Wall, 1f, false, none, false) == LandingVerdict.LandOnWall);
        Check("wall, normal -0.5 is still a landing", LandingRules.OnEnter(ContactKind.Wall, -0.5f, false, none, false) == LandingVerdict.LandOnWall);
        // a wall hit from underneath only lands on a floor below
        Check("wall, underside looks for a floor", LandingRules.OnEnter(ContactKind.Wall, -0.51f, false, none, false) == LandingVerdict.FloorUnderWallContact);
        Check("wall, flat underside looks for a floor", LandingRules.OnEnter(ContactKind.Wall, -1f, false, none, false) == LandingVerdict.FloorUnderWallContact);

        // floors: top lands, side lifts onto the edge, the underside is a head bump
        Check("floor, top lands", LandingRules.OnEnter(ContactKind.Floor, 1f, false, none, false) == LandingVerdict.LandOnFloorTop);
        Check("floor, normal 0.51 is the top", LandingRules.OnEnter(ContactKind.Floor, 0.51f, false, none, false) == LandingVerdict.LandOnFloorTop);
        Check("floor, normal 0.5 is not the top", LandingRules.OnEnter(ContactKind.Floor, 0.5f, false, none, false) == LandingVerdict.Ignore);
        Check("floor, side hit lifts onto the edge", LandingRules.OnEnter(ContactKind.Floor, 0f, false, none, false) == LandingVerdict.LandOnFloorSide);
        Check("floor, head bump is ignored", LandingRules.OnEnter(ContactKind.Floor, -1f, false, none, false) == LandingVerdict.Ignore);
        Check("floor, slanted underside is ignored", LandingRules.OnEnter(ContactKind.Floor, -0.3f, false, none, false) == LandingVerdict.Ignore);

        // contacts that must not start a landing
        Check("dead player ignores contacts", LandingRules.OnEnter(ContactKind.Floor, 1f, true, none, false) == LandingVerdict.Ignore);
        Check("on a wall, new contacts are ignored", LandingRules.OnEnter(ContactKind.Floor, 1f, false, PlayerSurface.Wall, false) == LandingVerdict.Ignore);
        Check("while snapping, a second contact is ignored", LandingRules.OnEnter(ContactKind.Wall, 0f, false, none, true) == LandingVerdict.Ignore);
        Check("while snapping, a floor contact is ignored", LandingRules.OnEnter(ContactKind.Floor, 1f, false, none, true) == LandingVerdict.Ignore);
        Check("on a floor, a wall contact still counts", LandingRules.OnEnter(ContactKind.Wall, 0f, false, PlayerSurface.Floor, false) == LandingVerdict.LandOnWall);
        Check("other objects are ignored", LandingRules.OnEnter(ContactKind.Other, 1f, false, none, false) == LandingVerdict.Ignore);

        // hanging on top of a wall
        Check("hangs on a wall's top", LandingRules.HangsOnWallTop(0.6f, false, true));
        Check("normal 0.5 is not the top of a wall", !LandingRules.HangsOnWallTop(0.5f, false, true));
        Check("a bounce wall that launched the player is not hung on", !LandingRules.HangsOnWallTop(1f, true, true));
        Check("a wall that does not hold the player is not hung on", !LandingRules.HangsOnWallTop(1f, false, false));
    }

    private static void StayAndExitRules()
    {
        Check("stay: airborne on a floor's top, falling, lands",
            LandingRules.ShouldLandOnStay(ContactKind.Floor, 1f, -2f, true, false, PlayerSurface.None));
        Check("stay: still rising fast does not land",
            !LandingRules.ShouldLandOnStay(ContactKind.Floor, 1f, 0.2f, true, false, PlayerSurface.None));
        Check("stay: velocity 0.1 counts as resting",
            LandingRules.ShouldLandOnStay(ContactKind.Floor, 1f, 0.1f, true, false, PlayerSurface.None));
        Check("stay: not airborne does nothing",
            !LandingRules.ShouldLandOnStay(ContactKind.Floor, 1f, 0f, false, false, PlayerSurface.None));
        Check("stay: snapping does nothing",
            !LandingRules.ShouldLandOnStay(ContactKind.Floor, 1f, 0f, true, true, PlayerSurface.None));
        Check("stay: already on a surface does nothing",
            !LandingRules.ShouldLandOnStay(ContactKind.Floor, 1f, 0f, true, false, PlayerSurface.Floor));
        Check("stay: a wall does not trigger it",
            !LandingRules.ShouldLandOnStay(ContactKind.Wall, 1f, 0f, true, false, PlayerSurface.None));
        Check("stay: a side contact does not trigger it",
            !LandingRules.ShouldLandOnStay(ContactKind.Floor, 0.5f, 0f, true, false, PlayerSurface.None));

        Check("exit: leaving a wall detaches",
            LandingRules.OnExit(ContactKind.Wall, PlayerSurface.Wall, true, false, false, false) == ExitVerdict.DetachFromWall);
        Check("exit: a moving wall carries the player until the jump",
            LandingRules.OnExit(ContactKind.Wall, PlayerSurface.Wall, true, true, false, false) == ExitVerdict.Ignore);
        Check("exit: a moving wall releases the player once airborne",
            LandingRules.OnExit(ContactKind.Wall, PlayerSurface.Wall, true, true, true, false) == ExitVerdict.DetachFromWall);
        Check("exit: contact flicker while snapping is ignored",
            LandingRules.OnExit(ContactKind.Wall, PlayerSurface.Wall, true, false, false, true) == ExitVerdict.Ignore);
        Check("exit: leaving a floor",
            LandingRules.OnExit(ContactKind.Floor, PlayerSurface.Floor, true, false, false, false) == ExitVerdict.LeaveFloor);
        Check("exit: a floor contact ending while on a wall is ignored",
            LandingRules.OnExit(ContactKind.Floor, PlayerSurface.Wall, true, false, false, false) == ExitVerdict.Ignore);
        Check("exit: a wall contact ending while on a floor is ignored",
            LandingRules.OnExit(ContactKind.Wall, PlayerSurface.Floor, true, false, false, false) == ExitVerdict.Ignore);
        Check("exit: while flying nothing happens",
            LandingRules.OnExit(ContactKind.Wall, PlayerSurface.None, true, false, true, false) == ExitVerdict.Ignore);
            Check("exit: letting go of a neighbouring wall changes nothing",
            LandingRules.OnExit(ContactKind.Wall, PlayerSurface.Wall, false, false, false, false) == ExitVerdict.Ignore);
        Check("hand over: a hanging player carries on to the stacked wall", LandingRules.CanHandOverWall(false));
        Check("hand over: a player that jumped does not", !LandingRules.CanHandOverWall(true));
    }

    private static void Geometry()
    {
        // the old formulas, written out again
        var wall = new Bounds(new Vector3(3f, 5f, 0f), new Vector3(0.8f, 6f, 1f));
        foreach (sbyte side in new sbyte[] { -1, 1 })
        {
            float half = 0.475f, hangOffset = 0.15f, y = 7.3f;
            LandingGeometry.HangOnWallSide(wall, side, half, y, hangOffset, out Vector2 via, out Vector2 target);
            float hangX = wall.center.x + side * (wall.extents.x + half - 0.01f);
            float hangY = wall.max.y - hangOffset;
            Check($"hang side {side}: via", Approximately(via, new Vector2(hangX, y)));
            Check($"hang side {side}: target", Approximately(target, new Vector2(hangX, hangY)));
        }

        var floor = new Bounds(new Vector3(10f, 2f, 0f), new Vector3(6f, 1f, 1f));
        Check("stand on floor", Approximately(LandingGeometry.StandOnFloor(floor, 11.5f, 0.425f), new Vector2(11.5f, floor.max.y + 0.425f)));

        float ratio = 1f / 3f, halfWidth = 0.475f, halfHeight = 0.425f, margin = halfWidth * ratio;
        foreach (float x in new[] { 6f, 7.2f, 10f, 12.7f, 14f })
        {
            float clamped = Mathf.Clamp(x, floor.min.x + margin, floor.max.x - margin);
            Check($"lift onto edge from x {x}", Approximately(
                LandingGeometry.LiftOntoFloorEdge(floor, x, halfWidth, halfHeight, ratio),
                new Vector2(clamped, floor.max.y + halfHeight)));
        }

        // wall spans x 2.6..3.4, y 2..8
        Bounds Hanger(float x, float y) => new Bounds(new Vector3(x, y, 0f), new Vector3(0.95f, 0.85f, 1f));
        Check("beside wall: hanging on its right", LandingGeometry.IsBesideWall(Hanger(3.865f, 5f), wall, 1));
        Check("beside wall: hanging on its left", LandingGeometry.IsBesideWall(Hanger(2.135f, 5f), wall, -1));
        Check("beside wall: wrong side", !LandingGeometry.IsBesideWall(Hanger(3.865f, 5f), wall, -1));
        Check("beside wall: standing on top is not beside", !LandingGeometry.IsBesideWall(Hanger(3f, 8.425f), wall, 1));
        Check("beside wall: slid below its end", !LandingGeometry.IsBesideWall(Hanger(3.865f, 1.5f), wall, 1));
        Check("beside wall: still overlapping its end", LandingGeometry.IsBesideWall(Hanger(3.865f, 1.7f), wall, 1));

        float pad = 0.08f;
        Bounds Player(float x, float bottomY) => new Bounds(new Vector3(x, bottomY + 0.425f, 0f), new Vector3(0.95f, 0.85f, 1f));
        Check("standing on: right on top", LandingGeometry.IsStandingOn(Player(10f, floor.max.y), floor, pad));
        Check("standing on: within the padding", LandingGeometry.IsStandingOn(Player(10f, floor.max.y - 0.07f), floor, pad));
        Check("standing on: sunk past the padding", !LandingGeometry.IsStandingOn(Player(10f, floor.max.y - 0.09f), floor, pad));
        Check("standing on: beside the floor", !LandingGeometry.IsStandingOn(Player(6.4f, floor.max.y), floor, pad));
        Check("standing on: overlapping the end", LandingGeometry.IsStandingOn(Player(6.8f, floor.max.y), floor, pad));
    }

    private static void JumpStateCases()
    {
        var s = new JumpState();
        Check("fresh state: a tap does nothing", s.Decide(true) == JumpAction.None);

        s.Land();
        Check("landed, no tap: nothing", s.Decide(false) == JumpAction.None);
        Check("landed, tap: jump", s.Decide(true) == JumpAction.Jump);

        s.Jumped();
        Check("in the air after the jump: backflip", s.Decide(true) == JumpAction.DoubleJump);
        Check("in the air, no tap: nothing", s.Decide(false) == JumpAction.None);

        s.DoubleJumped();
        Check("after the backflip: nothing, the tap stays buffered", s.Decide(true) == JumpAction.None);

        s.Land();
        Check("landing again restores the jump", s.Decide(true) == JumpAction.Jump);
    }

    private static bool Approximately(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-8f;
}
