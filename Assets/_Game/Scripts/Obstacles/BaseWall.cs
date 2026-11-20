
using System;
using UnityEngine;
public enum WallType
{
    Default,
    Bounce,
    Electro,
    Moving,
    Lift,
    Disappearing
}

public abstract class BaseWall : MonoBehaviour, IInjectable<ISfxPlayer>
{
    [Header("Wall Settings")]
    [SerializeField] public float PlayersFrictionSpeed = 0.5f;
    [SerializeField] protected bool onlyRightWall;
    [SerializeField] protected bool onlyLeftWall;
    [SerializeField] protected bool fixIfOnTop = true;
    [SerializeField] protected WallType wallType;

    protected Animator _animator;
    private ISfxPlayer sfx;


    public WallType Type => wallType;
    public bool FixIfOnTop => fixIfOnTop;
    public bool OnlyRightWall => onlyRightWall;
    public bool OnlyLeftWall => onlyLeftWall;

    // Behaviour switches the player reads instead of checking WallType itself.
    // Override in a new wall class to change how the player reacts to it.
    public virtual bool NotifiesPlayerOnTouch => wallType != WallType.Bounce;
    public virtual bool ReleasesPlayerOnJump => wallType == WallType.Moving;

    public event Action<IWallRider> OnPlayerTouched;
    public event Action<IWallRider> OnPlayerLeft;


    public void Inject(ISfxPlayer service) => sfx = service;

    protected void Initialize()
    {
        if (GetComponent<Animator>() != null)
            _animator = GetComponent<Animator>();
    }

    public virtual void Touched(IWallRider player)
    {
        OnPlayerTouched?.Invoke(player);
        
    }
    public virtual void Left(IWallRider player)
    {
        OnPlayerLeft?.Invoke(player);
    }
    public virtual void Staying(IWallRider player)
    {
    }
    protected void PlayLandAudio(EType_Gameplay_SFX type)
    {
        sfx?.Play(EType_SourceDataType.Gameplay, type);
    }
}