/// <summary>Plays the UI sound effects through whatever ISfxPlayer it is given.</summary>
public sealed class SfxUiSound : IUiSound
{
    private readonly ISfxPlayer sfx;

    public SfxUiSound(ISfxPlayer sfx) => this.sfx = sfx;

    public void Play(EType_UI_SFX effect) => sfx.Play(EType_SourceDataType.UI, effect);
}
