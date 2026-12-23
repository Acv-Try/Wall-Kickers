using System;

/// <summary>Where the mute choice is kept between launches.</summary>
public interface IMuteStore
{
    bool Load();
    void Save(bool muted);
}

/// <summary>
/// The game's mute switch. Keeps the choice in the store and hands every change to the
/// audio output it is given, so it has no Unity dependencies of its own.
/// </summary>
public sealed class SoundMute : IMuteSwitch
{
    private readonly IMuteStore store;
    private readonly Action<bool> applyToOutput;

    public bool IsMuted { get; private set; }

    public SoundMute(IMuteStore store, Action<bool> applyToOutput)
    {
        this.store = store;
        this.applyToOutput = applyToOutput;

        // the choice from the last launch holds from the first sound on
        IsMuted = store.Load();
        applyToOutput(IsMuted);
    }

    public void Toggle()
    {
        IsMuted = !IsMuted;
        applyToOutput(IsMuted);
        store.Save(IsMuted);
    }
}
