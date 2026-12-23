using System;

// Ports the UI view model depends on, so it never touches static events or singletons.
// GameFlow implements the two game ports; adapters in UI/Adapters cover sound.

/// <summary>What the game tells the UI.</summary>
public interface IGameSignals
{
    event Action RunStarted;
    event Action RunLost;
}

/// <summary>What the UI asks the game to do.</summary>
public interface IGameCommands
{
    void Pause();
    void Continue();
    void Restart();
}

/// <summary>What the game manager asks of the UI when a scene is ready.</summary>
public interface IUiLifecycle
{
    void Initialize();
}

public interface IUiSound
{
    void Play(EType_UI_SFX sfx);
}

/// <summary>Turns all of the game's sound off and on again.</summary>
public interface IMuteSwitch
{
    bool IsMuted { get; }
    void Toggle();
}
