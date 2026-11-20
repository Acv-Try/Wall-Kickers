using UnityEngine;
using UnityEngine.UI;

/// <summary>The mute button's icon: shows one sprite while sound is on, another while it is off.</summary>
public sealed class MuteIcon
{
    private readonly Image image;
    private readonly Sprite active;
    private readonly Sprite disabled;
    private bool isMute = true;

    public MuteIcon(Image image, Sprite active, Sprite disabled)
    {
        this.image = image;
        this.active = active;
        this.disabled = disabled;
    }

    public void Toggle()
    {
        isMute = !isMute;
        image.sprite = isMute ? active : disabled;
    }
}
