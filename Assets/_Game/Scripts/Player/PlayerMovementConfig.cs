using UnityEngine;

/// <summary>
/// All player movement tuning in one place. Defaults reproduce the previous prefab feel
/// (JumpForceSide 4.5, StartJumpForceUp 7, hold force 20 for 0.4s, fall gravity x4).
/// Speeds are in world units per second, accelerations in units per second squared.
/// </summary>
[CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "Data/Player Movement Config")]
public class PlayerMovementConfig : ScriptableObject
{
    [Header("Launch (jump and backflip)")]
    public float launchSpeedX = 4.5f;
    public float launchSpeedY = 7f;

    [Header("Hold to jump higher")]
    [Tooltip("How long after a launch holding the screen keeps overriding gravity.")]
    public float holdTime = 0.4f;
    [Tooltip("Vertical speed at the start of the hold window.")]
    public float holdStartSpeedY = 7f;
    [Tooltip("Vertical speed at the end of the hold window (linear in between).")]
    public float holdEndSpeedY = 7f;

    [Header("Bounce wall")]
    [Tooltip("Sideways speed of a bounce launch compared to a normal jump.")]
    public float bounceSpeedScaleX = 1.07f;
    [Tooltip("Upward speed of a bounce launch compared to a normal jump, held or not.")]
    public float bounceSpeedScaleY = 1.07f;

    [Header("Gravity")]
    public float riseGravity = 19.62f;
    public float fallGravity = 39.24f;
    [Tooltip("Below this vertical speed the player counts as falling and uses fallGravity.")]
    public float fallSpeedThreshold = -0.2f;
    public float terminalFallSpeed = 30f;

    [Header("Ground")]
    public float runSpeed = 4.5f;

    [Header("Input")]
    [Tooltip("A tap is remembered this long so a jump pressed slightly early still fires on landing.")]
    public float inputBufferTime = 0.1f;

    [Header("Landing")]
    public float overlapPadding = 0.08f;
    [Tooltip("After landing on top of a wall the player hangs on its side. This is how far below the wall's top edge the player's centre ends up.")]
    public float wallTopHangOffset = 0.15f;
    public float floorEdgeNudgeRatio = 1f / 3f;
    [Tooltip("Units per second the player is pulled onto a platform after landing.")]
    public float landingSnapSpeed = 30f;

    [Header("Original reference")]
    [Tooltip("Pixels per world unit used when applying the original-game numbers.")]
    public float originalPixelsPerUnit = 16f;

    /// <summary>
    /// Original game numbers decoded from libKumoGame.so (pixels): launch 150/250,
    /// gravity 500, hold override 250 -> 75 over 0.5s, terminal fall 325, run 125.
    /// </summary>
    [ContextMenu("Apply Original Reference Numbers")]
    public void ApplyOriginalReference()
    {
        float k = 1f / Mathf.Max(0.0001f, originalPixelsPerUnit);
        launchSpeedX = 150f * k;
        launchSpeedY = 250f * k;
        holdTime = 0.5f;
        holdStartSpeedY = 250f * k;
        holdEndSpeedY = 75f * k;
        riseGravity = 500f * k;
        fallGravity = 500f * k;
        terminalFallSpeed = 325f * k;
        runSpeed = 125f * k;
    }
}
