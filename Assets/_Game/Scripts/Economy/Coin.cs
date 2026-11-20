using UnityEngine;

public class Coin : MonoBehaviour, IInjectable<ISfxPlayer>, IInjectable<ICoinWallet>
{
    [SerializeField] private int value = 1;
    private ISfxPlayer sfx;
    private ICoinWallet wallet;

    void IInjectable<ISfxPlayer>.Inject(ISfxPlayer service) => sfx = service;
    void IInjectable<ICoinWallet>.Inject(ICoinWallet service) => wallet = service;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        Collect();
    }
    private void Collect()
    {
        sfx?.Play(EType_SourceDataType.Gameplay, EType_Gameplay_SFX.Coin_Collect);
        wallet?.AddCoins(value);
        Destroy(this);
    }
}
