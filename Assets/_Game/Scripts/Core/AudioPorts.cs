using System;

// Sound as the rest of the game sees it. Callers say which source bank and which effect
// they mean; they never hold the audio manager or its sound data.

/// <summary>Plays sound effects. Implemented by AudioManager, handed out by GameInstaller.</summary>
public interface ISfxPlayer
{
    void Play<T>(EType_SourceDataType source, T sfx) where T : Enum;
    /// <summary>Plays the effect and remembers it, so Stop can cut it short.</summary>
    void PlayAndTrack<T>(EType_SourceDataType source, T sfx) where T : Enum;
    void Stop<T>(T sfx) where T : Enum;
}

/// <summary>The coins the player has collected.</summary>
public interface ICoinWallet
{
    int Coins { get; }
    void AddCoins(int amount);
}
