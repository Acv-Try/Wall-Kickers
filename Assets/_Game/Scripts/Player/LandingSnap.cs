using UnityEngine;

/// <summary>
/// The short move that puts the player in place after a landing: straight to a target, or
/// first to a via point and then to the target. Pure math, it moves nothing itself.
/// </summary>
public sealed class LandingSnap
{
    private const float ArriveSqrDistance = 0.0001f;

    private bool hasVia;
    private Vector2 via;
    private Vector2 target;

    public bool Active { get; private set; }

    public void Begin(Vector2 target)
    {
        hasVia = false;
        this.target = target;
        Active = true;
    }

    /// <summary>Snaps in two straight legs: first to via, then to target.</summary>
    public void Begin(Vector2 via, Vector2 target)
    {
        Begin(target);
        this.via = via;
        hasVia = true;
    }

    public void Cancel() => Active = false;

    /// <summary>Moves one fixed step. finished is true on the step that reaches the target.</summary>
    public Vector2 Step(Vector2 position, float speed, float dt, out bool finished)
    {
        finished = false;
        Vector2 goal = hasVia ? via : target;

        position = Vector2.MoveTowards(position, goal, speed * dt);
        if ((position - goal).sqrMagnitude >= ArriveSqrDistance) return position;

        if (hasVia)
        {
            hasVia = false;
            return position;
        }

        Active = false;
        finished = true;
        return position;
    }
}
