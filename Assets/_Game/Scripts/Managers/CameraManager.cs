using System.Collections;
using UnityEngine;

/// <summary>
/// Decides what the camera does through a run: starts it, freezes it when the player dies and
/// brings it back after a respawn. GameManager tells it what happened through ICameraControl,
/// level checkpoints steer it through ICameraRig. GameInstaller hands in the camera box.
/// </summary>
public class CameraManager : MonoBehaviour, ICameraControl, ICameraRig, ICameraStateSource
{
    [SerializeField] private CameraController controller;
    private ICameraBoxControl box;
    private Vector3 initialCenter;
    private float initialLeftOffset;
    private float initialRightOffset;
    private Coroutine coroutine;
    private Transform player;

    public CameraState State { get; private set; } = CameraState.Frozen;

    public void Construct(ICameraBoxControl box, ICameraBounds bounds)
    {
        this.box = box;
        controller.Construct(bounds);
    }

    public void Initialize(Vector3 startCenter, float leftOffset, float rightOffset, Transform playerTransform)
    {
        player = playerTransform;
        box.SetPlayer(playerTransform);
        box.SetCenter(startCenter);
        box.SetOffsets(leftOffset, rightOffset);
        controller.SetInitial(startCenter);

        initialCenter = startCenter;
        initialLeftOffset = leftOffset;
        initialRightOffset = rightOffset;
    }

    public void SetState(CameraState newState) => State = newState;

    public void StartFollowing()
    {
        if (State == CameraState.Following) return;
        controller.EaseIntoFollow();
        SetState(CameraState.Following);
    }

    public void SetBounds(Vector3 center, float leftOffset, float rightOffset)
    {
        box.SetCenter(center);
        box.SetOffsets(leftOffset, rightOffset);
    }

    public void PlayerDied()
    {
        // a respawn sequence that was still running belongs to the life that just ended
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            coroutine = null;
        }
        SetState(CameraState.Frozen);
        controller.HideDeadline();
        controller.Shake();
        controller.PauseMovement();
    }

    public void Replay(Transform respawnedPlayer)
    {
        player = respawnedPlayer;
        if (coroutine != null) StopCoroutine(coroutine);
        box.SetPlayer(respawnedPlayer);
        box.SetCenter(initialCenter);
        box.SetOffsets(initialLeftOffset, initialRightOffset);
        controller.ResetLookAhead();
        coroutine = StartCoroutine(RespawnSequence());
    }

    // The camera goes back to the start and the deadline comes back. They are separate
    // conditions: the camera may never settle if the player is already climbing, but the
    // deadline must still return as soon as it is below the player.
    private IEnumerator RespawnSequence()
    {
        controller.StartReturning();
        controller.ResumeMovement();

        bool arrived = false;
        bool deadlineShown = false;
        while (!arrived || !deadlineShown)
        {
            if (!arrived && (controller.HasReachedTarget || State == CameraState.Following))
            {
                // back at the start, or the player took off and the normal follow speed applies
                controller.StopReturning();
                arrived = true;
            }
            if (!deadlineShown && player != null && controller.IsDeadlineClearOf(player.position.y))
            {
                controller.ShowDeadline();
                deadlineShown = true;
            }
            yield return null;
        }
        coroutine = null;
    }
}
