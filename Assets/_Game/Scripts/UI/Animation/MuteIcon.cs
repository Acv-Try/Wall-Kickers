using UnityEngine;
using UnityEngine.UI;

/// <summary>The mute button's icon: shows one sprite while sound is on, another while it is off.</summary>
public sealed class MuteIcon
{
    private readonly Image image;
    private readonly Sprite soundOn;
    private readonly Sprite soundOff;

    public MuteIcon(Image image, Sprite soundOn, Sprite soundOff)
    {
        this.image = image;
        this.soundOn = soundOn;
        this.soundOff = soundOff;
    }

    public void Show(bool muted) => image.sprite = muted ? soundOff : soundOn;
}
