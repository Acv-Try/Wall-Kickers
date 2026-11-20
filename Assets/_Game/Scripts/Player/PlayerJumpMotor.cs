using UnityEngine;

/// <summary>
/// Pure movement math for the player: launch velocity, hold-to-jump-higher and gravity.
/// It owns no Unity components, so it can be tested without physics.
/// Vertical height while held is a velocity override (frame rate independent), not a force.
/// </summary>
public sealed class PlayerJumpMotor
{
    private readonly PlayerMovementConfig config;
    private float holdTimer;
    private bool holdAvailable;

    public PlayerJumpMotor(PlayerMovementConfig config)
    {
        this.config = config;
    }

    public void Reset()
    {
        holdTimer = 0f;
        holdAvailable = false;
    }

    public Vector2 Launch(sbyte side)
    {
        holdTimer = 0f;
        holdAvailable = true;
        return new Vector2(config.launchSpeedX * side, config.launchSpeedY);
    }

    public Vector2 RunVelocity(sbyte side) => new Vector2(config.runSpeed * side, 0f);

    /// <summary>Advances airborne velocity by one fixed step.</summary>
    public Vector2 Step(Vector2 velocity, float dt, bool holding)
    {
        if (holdAvailable && holding && holdTimer < config.holdTime)
        {
            holdTimer += dt;
            float t = Mathf.Clamp01(holdTimer / config.holdTime);
            velocity.y = Mathf.Lerp(config.holdStartSpeedY, config.holdEndSpeedY, t);
            return velocity;
        }

        // releasing ends the hold window for this jump
        holdAvailable = false;

        float gravity = velocity.y < config.fallSpeedThreshold ? config.fallGravity : config.riseGravity;
        velocity.y = Mathf.Max(velocity.y - gravity * dt, -config.terminalFallSpeed);
        return velocity;
    }
}
