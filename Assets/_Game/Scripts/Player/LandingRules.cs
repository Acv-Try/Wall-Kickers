using UnityEngine;

/// <summary>What the player is standing on, or none while it flies or hangs off a wall.</summary>
public enum PlayerSurface { None, Wall, Floor }

/// <summary>What a touched object is, from its tag.</summary>
public enum ContactKind { Other, Wall, Floor }

/// <summary>What a new contact means for the player.</summary>
public enum LandingVerdict
{
    /// <summary>Nothing happens.</summary>
    Ignore,
    LandOnWall,
    /// <summary>The player hit a wall from underneath. It only lands if a floor is right under it.</summary>
    FloorUnderWallContact,
    /// <summary>Landed on a floor from above.</summary>
    LandOnFloorTop,
    /// <summary>Ran into the side of a floor: land and be lifted onto its top edge.</summary>
    LandOnFloorSide
}

/// <summary>What a contact that ended means for the player.</summary>
public enum ExitVerdict
{
    Ignore,
    /// <summary>The player lost the wall it was on. Another wall it still touches may take over.</summary>
    DetachFromWall,
    LeaveFloor
}

/// <summary>
/// The decisions the player makes about contacts, without any physics: given what the callbacks
/// know, they say what the contact means. PlayerController gathers the inputs and acts on the
/// verdict. Plain static functions, so they can be checked without running the game.
/// </summary>
public static class LandingRules
{
    /// <summary>A contact normal steeper than this counts as the top (or underside) of a wall or floor.</summary>
    public const float TopContactNormal = 0.5f;

    /// <summary>A player falling slower than this upwards speed counts as resting on a floor.</summary>
    public const float RestingVelocityY = 0.1f;

    public static LandingVerdict OnEnter(ContactKind kind, float contactNormalY, bool isDead, PlayerSurface surface, bool snapping)
    {
        if (isDead || surface == PlayerSurface.Wall) return LandingVerdict.Ignore;
        // A wall and a floor that meet (a floor ending at a wall) touch the player in the same
        // physics step, and Unity calls their handlers in any order. The first landing owns the
        // step: while its snap is running, the second contact must not start another landing.
        if (snapping) return LandingVerdict.Ignore;

        switch (kind)
        {
            case ContactKind.Wall:
                return contactNormalY < -TopContactNormal ? LandingVerdict.FloorUnderWallContact : LandingVerdict.LandOnWall;

            case ContactKind.Floor:
                // Decide from the contact itself. A floor's pivot is not its top (the pivot sits about
                // 0.6 below the collider), so comparing positions made a head bump on a floor's
                // underside count as landing on it.
                if (contactNormalY > TopContactNormal) return LandingVerdict.LandOnFloorTop;
                if (Mathf.Approximately(contactNormalY, 0f)) return LandingVerdict.LandOnFloorSide;
                return LandingVerdict.Ignore; // hitting a floor from underneath is not a landing

            default:
                return LandingVerdict.Ignore;
        }
    }

    /// <summary>
    /// Safety net: a contact Enter fires only once, so a player who lets go of a wall while already
    /// resting on a floor would stay airborne on it forever. Resting on a floor from above is a
    /// landing, whatever the Enter events did before.
    /// </summary>
    public static bool ShouldLandOnStay(ContactKind kind, float contactNormalY, float velocityY, bool airborne, bool snapping, PlayerSurface surface) =>
        airborne && !snapping && surface == PlayerSurface.None
        && kind == ContactKind.Floor
        && contactNormalY > TopContactNormal
        && velocityY <= RestingVelocityY;

    public static ExitVerdict OnExit(ContactKind kind, PlayerSurface surface, bool leftCurrentWall, bool wallCarriesPlayer, bool airborne, bool snapping)
    {
        if (kind == ContactKind.Wall && surface == PlayerSurface.Wall)
        {
            // where walls are stacked the player touches two at once: letting go of the neighbour changes nothing
            if (!leftCurrentWall) return ExitVerdict.Ignore;
            // a moving wall carries the player until the player jumps off
            if (wallCarriesPlayer && !airborne) return ExitVerdict.Ignore;
            // contact can flicker while the player is being moved to its hang spot
            if (snapping) return ExitVerdict.Ignore;
            return ExitVerdict.DetachFromWall;
        }

        if (kind == ContactKind.Floor && surface == PlayerSurface.Floor) return ExitVerdict.LeaveFloor;
        return ExitVerdict.Ignore;
    }

    /// <summary>
    /// A player sliding off the end of its wall carries on to the wall stacked next to it. Only
    /// a player still hanging does: one that jumped is leaving.
    /// </summary>
    public static bool CanHandOverWall(bool airborne) => !airborne;

    /// <summary>
    /// After landing on a wall's top the player slides off to its side and hangs there. A bounce wall
    /// has already launched the player (airborne), so there is nothing to hang on.
    /// </summary>
    public static bool HangsOnWallTop(float contactNormalY, bool airborne, bool wallHoldsPlayerOnTop) =>
        !airborne && contactNormalY > TopContactNormal && wallHoldsPlayerOnTop;
}
