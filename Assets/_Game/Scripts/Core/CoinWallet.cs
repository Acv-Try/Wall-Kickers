/// <summary>Plain C# coin counter, created once per scene by GameInstaller.</summary>
public sealed class CoinWallet : ICoinWallet
{
    public int Coins { get; private set; }

    public void AddCoins(int amount) => Coins += amount;
}
