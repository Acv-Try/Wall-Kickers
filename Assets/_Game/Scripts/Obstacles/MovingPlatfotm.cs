public class MovingPlatform : BaseWall
{
    public override void Touched(IWallRider player)
    {
        base.Touched(player);
        player.SetCarrier(transform);
    }

    public override void Left(IWallRider player)
    {
        base.Left(player);
        player.SetCarrier(null);
    }
}