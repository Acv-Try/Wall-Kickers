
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

    /// <summary>
    /// The side a player landing on top must hang on, in world terms: -1 left, 1 right, 0 either.
    /// Only Left and Only Right describe the unturned wall, so a mirrored wall answers the other way.
    /// </summary>
    public sbyte ForcedHangSide
    {
        get
        {
            int side = onlyRightWall ? 1 : onlyLeftWall ? -1 : 0;
            bool mirrored = transform.TransformVector(Vector3.right).x < 0f;
            return (sbyte)(mirrored ? -side : side);
        }
    }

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