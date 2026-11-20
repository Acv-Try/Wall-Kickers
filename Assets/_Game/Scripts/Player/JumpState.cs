/// <summary>What a buffered tap does right now.</summary>
public enum JumpAction { None, Jump, DoubleJump }

/// <summary>
/// Which jumps the player has left: one jump from a surface, then one backflip in the air.
/// Landing resets it. Knows nothing about input timing or physics.
/// </summary>
public sealed class JumpState
{
    private bool canJump;
    private bool canDoubleJump;

    /// <summary>Back on a surface: the jump is ready, the backflip is not.</summary>
    public void Land()
    {
        canJump = true;
        canDoubleJump = false;
    }

    /// <summary>The player jumped: the backflip becomes available.</summary>
    public void Jumped()
    {
        canJump = false;
        canDoubleJump = true;
    }

    public void DoubleJumped() => canDoubleJump = false;

    /// <summary>
    /// What a tap does. None means the tap stays buffered until it expires or the player lands.
    /// </summary>
    public JumpAction Decide(bool tapRequested)
    {
        if (!tapRequested) return JumpAction.None;
        if (canJump) return JumpAction.Jump;
        if (canDoubleJump) return JumpAction.DoubleJump;
        return JumpAction.None;
    }
}
