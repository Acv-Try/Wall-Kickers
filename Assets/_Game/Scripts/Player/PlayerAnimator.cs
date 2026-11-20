using System.Collections;
using UnityEngine;

public class PlayerAnimator : MonoBehaviour, IInjectable<ISfxPlayer>
{
    //[SerializeField] private GameObject puffEffectOB;
    [SerializeField] private PuffEffect puffEffect;
    [SerializeField] private DeathParticleEffect burstEffect;
    [SerializeField] private Vector3 puffEffectOffset;

    private Animator playerAnimator;
    private IPlayerMotionEvents controller;
    private SpriteRenderer spriteRenderer;
    private ISfxPlayer sfx;
    private Coroutine coroutine;
    public SpriteRenderer SpriteRenderer => spriteRenderer;

    public void Inject(ISfxPlayer service) => sfx = service;

    private void Awake()
    {
        playerAnimator = GetComponent<Animator>();
        controller = GetComponent<IPlayerMotionEvents>();
        Initialize();
    }
    public void Initialize()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        controller.OnDied -= OnDeath;
        controller.OnDied += OnDeath;

        controller.OnJump -= OnJump;
        controller.OnJump += OnJump;

        controller.OnDoubleJump -= OnDoubleJump;
        controller.OnDoubleJump += OnDoubleJump;

        controller.OnWallTouched -= OnWallTouched;
        controller.OnWallTouched += OnWallTouched;

        controller.OnFloorTouched -= OnFloorTouched;
        controller.OnFloorTouched += OnFloorTouched;

        controller.OnFloorLeft -= OnFloorLeft;
        controller.OnFloorLeft += OnFloorLeft;
    }
    private void OnDestroy()
    {
        if (controller != null)
        {
            controller.OnDied -= OnDeath;
            controller.OnJump -= OnJump;
            controller.OnDoubleJump -= OnDoubleJump;
            controller.OnWallTouched -= OnWallTouched;
            controller.OnFloorTouched -= OnFloorTouched;
            controller.OnFloorLeft -= OnFloorLeft;
        }
    }
    private void Start()
    {
        SetAnimations();
    }
    private void OnJump(sbyte side)
    {
        PlayJumpAudio();
        playerAnimator?.SetBool("isIdle", false);
        playerAnimator?.SetBool("isRunning", false);
        playerAnimator?.SetBool("isBackFlip", false);
        playerAnimator?.SetBool("isJump", true);
        PlayPuffEffect(side);
    }
    private void OnDoubleJump(sbyte side)
    {
        playerAnimator?.SetBool("isJump", false);
        playerAnimator?.SetBool("isBackFlip", true);
        PlayPuffEffect(side);
    }
    private void OnWallTouched()
    {
        playerAnimator?.SetBool("isJump", false);
        playerAnimator?.SetBool("isRunning", false);
        playerAnimator?.SetBool("isBackFlip", false);
        playerAnimator?.SetBool("isIdle", true);
    }

    private void OnFloorTouched()
    {
        playerAnimator?.SetBool("isBackFlip", false);
        playerAnimator?.SetBool("isJump", false);
        playerAnimator?.SetBool("isRunning", true);
    }
    private void OnFloorLeft()
    {
        playerAnimator?.SetBool("isRunning", false);
        playerAnimator?.SetBool("isJump", true);
    }
    private void OnDeath()
    {
        PlayDeathAudio();
        PlayBurstEffect();
    }

    public void PlayPuffEffect(sbyte side)
    {
        PuffEffect instance = Instantiate(
            puffEffect,
            transform.position + puffEffectOffset,
            Quaternion.identity
        );
        instance.transform.localScale = new Vector3(
            side,
            instance.transform.localScale.y,
            instance.transform.localScale.z
        );
    }
    public void PlayBurstEffect()
    {
        DeathParticleEffect instance = Instantiate(
            burstEffect,
            transform.position,
            Quaternion.identity);
    }

    public void SetAnimations()
    {
        playerAnimator?.SetBool("isJump", false);
        playerAnimator?.SetBool("isBackFlip", false);
        playerAnimator?.SetBool("isRunning", false);
        playerAnimator?.SetBool("isIdle", true);
    }
    private void PlayJumpAudio()
    {
        sfx?.Play(EType_SourceDataType.Character, EType_Gameplay_SFX.C_Monkey_Jump);
    }
    // Called as an animation event for double jump
    public void PlayDoubleJumpAudio()
    {
        sfx?.PlayAndTrack(EType_SourceDataType.Character, EType_Gameplay_SFX.C_Monkey_JumpEffect);
    }
    public void PlayDeathAudio()
    {
        sfx?.Stop(EType_Gameplay_SFX.C_Monkey_JumpEffect);
        sfx?.Play(EType_SourceDataType.Character, EType_Gameplay_SFX.C_Monkey_Death);
        sfx?.Play(EType_SourceDataType.Character, EType_Gameplay_SFX.C_Monkey_Death_Explosion);
    }
}
