using System.Collections;
using UnityEngine;

public class BounceWall : BaseWall
{
    [SerializeField] GameObject AnimationObject;
    [SerializeField] Transform HighestPoint;
    [SerializeField] Transform LowerPoint;
    private void Start()
    {
        Initialize();
    }
    public override void Touched(IWallRider player)
    {
        base.Touched(player);
        PlayLandAudio(EType_Gameplay_SFX.Land_Wall_Bounce);
        player.JumpFromBounce();


        if(player.Position.y > HighestPoint.position.y)
        {
          Animation(HighestPoint.position.y);  
        }
        else if(player.Position.y < LowerPoint.position.y)
        {
             Animation(LowerPoint.position.y);  
        }
        else
        {
            Animation(player.Position.y);   
        }
    }
    public override void Left(IWallRider player)
    {
        base.Left(player);
    }

    void Animation(float Ypos)
    { 
        GameObject AnimationObj = Instantiate(AnimationObject,new Vector2(transform.position.x, Ypos),Quaternion.identity);

        AnimationObj.GetComponent<Animator>().Play("BatutMid");
        Destroy(AnimationObj,1f);
    }
}
