using UnityEngine;

/// <summary>
/// The box the camera follows: it slides sideways when the player leaves it and rises with
/// the player. GameInstaller tells it whether the camera is following.
/// </summary>
public class CameraBox : MonoBehaviour, ICameraBounds, ICameraBoxControl
{
    [SerializeField] private float yOffset;

    private ICameraStateSource cameraState;
    private Transform playerTransform;
    private float centerX;
    private float centerY;
    private float leftOffset;
    private float rightOffset;

    public float CenterX => centerX;
    public float CenterY => centerY;

    public void Construct(ICameraStateSource cameraState) => this.cameraState = cameraState;

    public void SetPlayer(Transform player)
    {
        playerTransform = player;
    }
    public void SetCenter(Vector3 newCenter)
    {
        centerX = newCenter.x;
        centerY = newCenter.y;
    }
    public void SetOffsets(float newLeftOffset, float newRightOffset)
    {
        leftOffset = newLeftOffset;
        rightOffset = newRightOffset;
    }

    private void Update()
    {
        if (playerTransform == null) return;
        if (cameraState == null || cameraState.State != CameraState.Following) return;

        if (playerTransform.position.x > centerX + rightOffset)
            centerX = playerTransform.position.x - rightOffset;
        else if (playerTransform.position.x < centerX + leftOffset)
            centerX = playerTransform.position.x - leftOffset;

        centerY = Mathf.Max(centerY, playerTransform.position.y + yOffset);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Vector3 left = new Vector3(centerX + leftOffset, centerY, 0f);
        Vector3 right = new Vector3(centerX + rightOffset, centerY, 0f);
        Gizmos.DrawLine(left + Vector3.down * 5f, left + Vector3.up * 5f);
        Gizmos.DrawLine(right + Vector3.down * 5f, right + Vector3.up * 5f);
        Gizmos.DrawLine(left + Vector3.up * 5f, right + Vector3.up * 5f); // top border only
    }
}
