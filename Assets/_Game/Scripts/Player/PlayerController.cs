using System;
using UnityEngine;

public interface IPlayerController : IPlayerMotionEvents, IJumpInput
{
    public void Initialize();
}

/// <summary>
/// Rigidbody facade for the player. Movement math lives in PlayerJumpMotor, tap timing in
/// JumpInputBuffer and tuning in PlayerMovementConfig. This class only reacts to physics
/// contacts and applies the motor's velocity in FixedUpdate.
/// </summary>
public class PlayerController : MonoBehaviour, IPlayerController, IWallRider, IInjectable<IPlayerReports>
{
    [SerializeField] private PlayerMovementConfig config;
    [Header("Wall/Floor Priority")]
    [SerializeField] private LayerMask wallFloorMask;

    public event Action<sbyte> OnJump;
    public event Action<sbyte> OnDoubleJump;
    public event Action OnWallTouched;
    public event Action OnFloorTouched;
    public event Action OnFloorLeft;
    public event Action OnDied;

    private const int MaxOverlapResults = 8;

    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private ContactFilter2D contactFilter;
    private readonly Collider2D[] overlapBuffer = new Collider2D[MaxOverlapResults];
    private readonly Collider2D[] touchBuffer = new Collider2D[MaxOverlapResults];

    private PlayerJumpMotor motor;
    private JumpInputBuffer input;
    private IPlayerReports reports;

    private PlayerSurface surface;
    private bool airborne;
    private bool isDead;
    private readonly JumpState jumpState = new JumpState();
    private sbyte jumpSide = 1;
    private BaseWall currentWall;
    private Collider2D currentWallCollider;

    private readonly LandingSnap snap = new LandingSnap();
    private Transform snapCarrier;
    private Vector2 snapOffset; // the snap's position, relative to the carrier when there is one
    private bool verifyWallContact;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();

        if (config == null)
        {
            Debug.LogWarning("PlayerController has no PlayerMovementConfig assigned, using defaults.", this);
            config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
        }

        motor = new PlayerJumpMotor(config);
        input = new JumpInputBuffer(config.inputBufferTime);

        // Gravity is applied by PlayerJumpMotor, so the engine must not add its own.
        rb.gravityScale = 0f;
        // Smooths the rendered position between fixed steps so the camera does not jitter.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        contactFilter = new ContactFilter2D();
        contactFilter.SetLayerMask(wallFloorMask);
        contactFilter.useTriggers = false;
    }

    #region Public API
    public void Inject(IPlayerReports service) => reports = service;

    public void Initialize()
    {
        isDead = false;
        surface = PlayerSurface.None;
        airborne = false;
        jumpState.Land();
        currentWall = null;
        currentWallCollider = null;
        snap.Cancel();
        verifyWallContact = false;
        jumpSide = 1;

        motor.Reset();
        input.Clear();

        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        FlipScale(jumpSide);
    }

    public void HandleTouchBegan() => input.RegisterTap(Time.time, Time.frameCount);

    public void HandleTouchHeld() => input.RegisterHeld(Time.frameCount);

    /// <summary>Called by bounce walls. Always launches away from the wall.</summary>
    public void JumpFromBounce()
    {
        jumpState.Land();
        FlipScale(jumpSide);
        Jump(true);
    }

    public Vector3 Position => transform.position;

    public void SetCarrier(Transform carrier) => transform.SetParent(carrier);
    #endregion

    #region Jumping
    private void Jump(bool fromBounce = false)
    {
        jumpState.Jumped();
        airborne = true;
        snap.Cancel();

        OnJump?.Invoke(jumpSide);
        rb.linearVelocity = fromBounce ? motor.LaunchFromBounce(jumpSide) : motor.Launch(jumpSide);

        if (currentWall != null && currentWall.ReleasesPlayerOnJump)
        {
            currentWall.Left(this);
            currentWall = null;
            currentWallCollider = null;
            surface = PlayerSurface.None;
        }
    }

    private void DoubleJump()
    {
        jumpState.DoubleJumped();
        airborne = true;

        // The backflip goes against the current horizontal travel direction.
        sbyte travel = (sbyte)(rb.linearVelocity.x > 0f ? 1 : -1);
        jumpSide = (sbyte)-travel;

        OnDoubleJump?.Invoke(jumpSide);
        rb.linearVelocity = motor.Launch(jumpSide);
    }

    private void ConsumeJumpRequest()
    {
        JumpAction action = jumpState.Decide(input.HasRequest(Time.time));
        if (action == JumpAction.None) return; // the tap stays buffered until it expires or the player lands

        input.Consume();
        if (action == JumpAction.Jump) Jump();
        else DoubleJump();
    }
    #endregion

    #region Motion
    private void FixedUpdate()
    {
        if (isDead) return;

        reports?.ReportPosition(transform.position);
        float dt = Time.fixedDeltaTime;

        ConsumeJumpRequest();

        if (snap.Active)
        {
            ApplyLandingSnap(dt);
            return;
        }

        if (verifyWallContact)
        {
            verifyWallContact = false;
            ReleaseWallIfContactLost();
        }

        if (airborne)
        {
            rb.linearVelocity = motor.Step(rb.linearVelocity, dt, input.IsHeld(Time.frameCount));
            return;
        }

        if (surface == PlayerSurface.Floor)
        {
            rb.linearVelocity = motor.RunVelocity(jumpSide);
        }
        else if (surface == PlayerSurface.Wall && currentWall != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position += Vector2.down * currentWall.PlayersFrictionSpeed * dt;
        }
    }

    private void BeginLandingSnap(Vector2 target)
    {
        snapCarrier = null;
        snap.Begin(target);
        rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Snaps in two legs. With a carrier (a moving wall) the whole path is kept relative to it,
    /// so the wall cannot drive away from the spot the player is heading to.
    /// </summary>
    private void BeginLandingSnap(Vector2 via, Vector2 target, Transform carrier)
    {
        snapCarrier = carrier;
        Vector2 origin = SnapOrigin;
        snapOffset = rb.position - origin;
        snap.Begin(via - origin, target - origin);
        rb.linearVelocity = Vector2.zero;
    }

    private Vector2 SnapOrigin => snapCarrier != null ? (Vector2)snapCarrier.position : Vector2.zero;

    private void ApplyLandingSnap(float dt)
    {
        rb.linearVelocity = Vector2.zero;

        // a carried snap tracks its own offset: the body's position lags behind a moving carrier
        Vector2 from = snapCarrier != null ? snapOffset : rb.position;
        snapOffset = snap.Step(from, config.landingSnapSpeed, dt, out bool finished);
        rb.position = SnapOrigin + snapOffset;

        // contact events are ignored during the snap, so check the result once it is done
        if (finished) verifyWallContact = surface == PlayerSurface.Wall;
    }

    /// <summary>
    /// The player cannot stand on a wall. After landing on its top it slides off to the
    /// given side and hangs there, just under the top edge. The path goes sideways first
    /// and then down, so the player never passes through the wall's corner.
    /// </summary>
    private void BeginHangOnWallSide(Bounds wallBounds, sbyte side, Transform carrier)
    {
        LandingGeometry.HangOnWallSide(
            wallBounds, side, boxCollider.bounds.extents.x, rb.position.y, config.wallTopHangOffset,
            out Vector2 via, out Vector2 target);
        BeginLandingSnap(via, target, carrier);
    }

    private void ReleaseWallIfContactLost()
    {
        if (surface != PlayerSurface.Wall || currentWall == null || currentWallCollider == null) return;
        if (currentWall.ReleasesPlayerOnJump) return; // moving walls carry the player
        if (boxCollider.IsTouching(currentWallCollider)) return;

        LoseWall();
    }

    private void LoseWall()
    {
        if (LandingRules.CanHandOverWall(airborne) && TryGetWallBeside(out BaseWall next, out Collider2D nextCollider))
            HandOverToWall(next, nextCollider);
        else
            DetachFromWall();
    }

    /// <summary>Another wall the player is already touching on the same side. It gets no new Enter.</summary>
    private bool TryGetWallBeside(out BaseWall wall, out Collider2D wallCollider)
    {
        int count = boxCollider.GetContacts(touchBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D col = touchBuffer[i];
            if (col == null || col == currentWallCollider || !col.enabled || !col.CompareTag("Wall")) continue;
            if (!LandingGeometry.IsBesideWall(boxCollider.bounds, col.bounds, jumpSide)) continue;

            if (col.TryGetComponent(out wall))
            {
                wallCollider = col;
                return true;
            }
        }

        wall = null;
        wallCollider = null;
        return false;
    }

    private void HandOverToWall(BaseWall next, Collider2D nextCollider)
    {
        BaseWall previous = currentWall;
        currentWall = next;
        currentWallCollider = nextCollider;
        if (previous == next) return;

        previous?.Left(this);
        next.Touched(this);
    }

    private void DetachFromWall()
    {
        surface = PlayerSurface.None;
        airborne = true;
        currentWall?.Left(this);
        currentWall = null;
        currentWallCollider = null;
    }

    private void FlipScale(sbyte side)
    {
        transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * side, transform.localScale.y, transform.localScale.z);
    }
    #endregion

    #region Landing
    private void LandOnWall(Collision2D collision, float contactNormalY)
    {
        airborne = false;
        surface = PlayerSurface.Wall;
        rb.linearVelocity = Vector2.zero;
        motor.Reset();

        currentWall = collision.gameObject.GetComponent<BaseWall>();
        currentWallCollider = collision.collider;
        Bounds wallBounds = currentWallCollider.bounds;
        // measured from the collider, because a wall's pivot is not always at its middle
        jumpSide = (sbyte)(transform.position.x > wallBounds.center.x ? 1 : -1);

        jumpState.Land();
        currentWall.Touched(this);
        if (currentWall.NotifiesPlayerOnTouch)
            OnWallTouched?.Invoke();

        if (LandingRules.HangsOnWallTop(contactNormalY, airborne, currentWall.FixIfOnTop))
        {
            sbyte forcedSide = currentWall.ForcedHangSide;
            if (forcedSide != 0) jumpSide = forcedSide;

            Transform carrier = currentWall.ReleasesPlayerOnJump ? currentWall.transform : null;
            BeginHangOnWallSide(wallBounds, jumpSide, carrier);
        }
        FlipScale(jumpSide);
    }

    private void LandOnFloorFromWallContact(Collider2D floorCollider)
    {
        airborne = false;
        surface = PlayerSurface.Floor;
        currentWall = null;
        rb.linearVelocity = Vector2.zero;
        motor.Reset();

        jumpState.Land();
        OnFloorTouched?.Invoke();

        BeginLandingSnap(LandingGeometry.StandOnFloor(
            floorCollider.bounds, transform.position.x, boxCollider.bounds.extents.y));
    }

    private void LandOnFloor(Collision2D collision, bool sideHit)
    {
        airborne = false;
        surface = PlayerSurface.Floor;
        motor.Reset();
        jumpState.Land();
        FlipScale(jumpSide);
        OnFloorTouched?.Invoke();

        // a side hit lifts the player onto the floor's top edge
        if (sideHit)
        {
            BeginLandingSnap(LandingGeometry.LiftOntoFloorEdge(
                collision.collider.bounds,
                transform.position.x,
                boxCollider.bounds.extents.x,
                boxCollider.bounds.extents.y,
                config.floorEdgeNudgeRatio));
        }
    }

    private bool TryGetLandingFloor(out Collider2D floorCollider)
    {
        floorCollider = null;
        Vector2 size = boxCollider.size + new Vector2(config.overlapPadding, config.overlapPadding);
        Vector2 center = (Vector2)transform.position + boxCollider.offset;

        int count = Physics2D.OverlapBox(center, size, 0f, contactFilter, overlapBuffer);

        for (int i = 0; i < count; i++)
        {
            var col = overlapBuffer[i];
            if (col == null || !col.CompareTag("Floor")) continue;

            if (LandingGeometry.IsStandingOn(boxCollider.bounds, col.bounds, config.overlapPadding))
            {
                floorCollider = col;
                return true;
            }
        }
        return false;
    }
    #endregion

    #region Collision callbacks
    private static ContactKind KindOf(GameObject other)
    {
        if (other.CompareTag("Wall")) return ContactKind.Wall;
        if (other.CompareTag("Floor")) return ContactKind.Floor;
        return ContactKind.Other;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        ContactKind kind = KindOf(collision.gameObject);
        float normalY = kind == ContactKind.Other ? 0f : collision.contacts[0].normal.y;

        switch (LandingRules.OnEnter(kind, normalY, isDead, surface, snap.Active))
        {
            case LandingVerdict.LandOnWall:
                LandOnWall(collision, normalY);
                break;
            case LandingVerdict.FloorUnderWallContact:
                if (TryGetLandingFloor(out Collider2D landingFloor))
                    LandOnFloorFromWallContact(landingFloor);
                break;
            case LandingVerdict.LandOnFloorTop:
                LandOnFloor(collision, sideHit: false);
                break;
            case LandingVerdict.LandOnFloorSide:
                LandOnFloor(collision, sideHit: true);
                break;
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (isDead) return;

        bool wallCarriesPlayer = currentWall != null && currentWall.ReleasesPlayerOnJump;
        bool leftCurrentWall = collision.collider == currentWallCollider;
        switch (LandingRules.OnExit(KindOf(collision.gameObject), surface, leftCurrentWall, wallCarriesPlayer, airborne, snap.Active))
        {
            case ExitVerdict.DetachFromWall:
                LoseWall();
                break;
            case ExitVerdict.LeaveFloor:
                surface = PlayerSurface.None;
                airborne = true;
                OnFloorLeft?.Invoke();
                break;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (isDead) return;
        ContactKind kind = KindOf(collision.gameObject);
        if (surface == PlayerSurface.Wall && kind == ContactKind.Wall && currentWall != null)
            currentWall.Staying(this);

        if (kind == ContactKind.Floor
            && LandingRules.ShouldLandOnStay(kind, collision.GetContact(0).normal.y, rb.linearVelocity.y, airborne, snap.Active, surface))
            LandOnFloor(collision, sideHit: false);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.gameObject.CompareTag("Dead")) return;
        if (isDead) return;
        isDead = true;

        gameObject.SetActive(false);
        OnDied?.Invoke();
        reports?.ReportDeath();
    }
    #endregion
}
