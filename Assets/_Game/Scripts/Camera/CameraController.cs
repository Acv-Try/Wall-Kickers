using UnityEngine;
using DG.Tweening;
using System.Collections;
//using Unity.VisualScripting.Dependencies.NCalc;
//using Unity.VisualScripting;


public class CameraController : MonoBehaviour
{

    [SerializeField] private float followingSpeed;
    [SerializeField] private float returningSpeed;
    [Tooltip("Seconds the camera takes to build up to its follow speed when it starts following.")]
    [SerializeField] private float followEaseDuration = 1.2f;
    [SerializeField] private float lookAheadAmount;
    [SerializeField] private float lookAheadLerpSpeed;
    [SerializeField] private GameObject deathLine;
    [SerializeField] private float deathLineOffset;
    public Camera cameraMain;
    [SerializeField] private float shakeDuration;
    [SerializeField] private float shakeStrength;
    [SerializeField] private int shakeVibrato;
    [SerializeField] private float shakeRandomness;
    // player half height plus the deadline's half height, with some room
    private const float DeadlineClearance = 1.5f;
    private bool canMove = true;
    private bool isReturning;
    private float lastBoxCentreX;
    private float lookAheadOffset;
    // time since following started; starts out finished so nothing else is slowed down
    private float followEaseTime = float.MaxValue;
    private ICameraBounds box;

    public void Construct(ICameraBounds box) => this.box = box;

    private void Start()
    {
        CalcDeadlinePos();
    }
    
    public void SetInitial(Vector3 startCenter)
    {
        transform.position = startCenter;

    }
    private void CalcDeadlinePos()
    {
        float x = deathLine.transform.localPosition.x;
        float y = -deathLineOffset;
        float z = deathLine.transform.localPosition.z;
        deathLine.transform.localPosition = new Vector3(x, y, z);
    }
    public void PauseMovement() => canMove = false;
    public void ResumeMovement() => canMove = true;
    public void StartReturning() => isReturning = true;
    public void StopReturning() => isReturning = false;
    /// <summary>The camera starts from a standstill and speeds up instead of jumping into motion.</summary>
    public void EaseIntoFollow() => followEaseTime = 0f;
    public void HideDeadline() => deathLine.SetActive(false);
    public void ShowDeadline() => deathLine.SetActive(true);

    /// <summary>
    /// True when the deadline sits far enough below the given height that showing it cannot
    /// kill a player standing there. The deadline is a child of the camera, so while the camera
    /// is still coming back down it can be above the respawned player.
    /// </summary>
    public bool IsDeadlineClearOf(float playerY) => deathLine.transform.position.y < playerY - DeadlineClearance;
    public void Shake() => transform.DOShakePosition(shakeDuration, shakeStrength, shakeVibrato, shakeRandomness);

    public void ResetLookAhead()
    {
        lastBoxCentreX = box.CenterX;
        lookAheadOffset = 0f;
    }
    public bool HasReachedTarget
    {
        get
        {
            var target = new Vector3(box.CenterX, box.CenterY, -10f);
            return Vector3.Distance(transform.position, target) < 0.05f;
        }
    }
    private void Update()
    {
        if (!canMove) return;
        LookAheadOffset(box.CenterX);
        
        FollowBox(box.CenterX, box.CenterY);
    }
    private void LookAheadOffset(float centerX)
    {
        float currentBox = centerX;
        float delta = currentBox - lastBoxCentreX;
        lastBoxCentreX = currentBox;

        float targetOffset = Mathf.Abs(delta) > 0.0001f
            ? Mathf.Sign(delta) * lookAheadAmount
            : 0f; // hold last value if box didn't move this frame

        lookAheadOffset = Mathf.Lerp(lookAheadOffset, targetOffset, lookAheadLerpSpeed * Time.deltaTime);

    }
    private void FollowBox(float centerX, float centerY)
    {
        float speed = isReturning ? returningSpeed : followingSpeed * FollowEase();
        float x = centerX + lookAheadOffset;
        float y = centerY;
        transform.position = Vector3.Lerp(
            transform.position,
            new Vector3(x, y, -10f),
            speed * Time.deltaTime
        );
    }
    private float FollowEase()
    {
        if (followEaseTime >= followEaseDuration) return 1f;
        followEaseTime += Time.deltaTime;
        return Mathf.SmoothStep(0f, 1f, followEaseTime / followEaseDuration);
    }
}