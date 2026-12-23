using System;

public enum UiScreen
{
    MainMenu,
    Playing,
    Paused,
    Settings,
    Lost
}

/// <summary>
/// Presentation logic for the whole in-game UI: which screen is active, what the HUD
/// shows and what each button does. Has no Unity dependencies, so it can be unit-tested.
/// </summary>
public sealed class GameUiViewModel : IDisposable
{
    private readonly IGameSignals signals;
    private readonly IGameCommands commands;
    private readonly IUiSound sound;
    private readonly IMuteSwitch mute;
    private readonly IScoreEvents score;
    private readonly ScoreModel scoreModel;

    public Observable<UiScreen> Screen { get; } = new Observable<UiScreen>(UiScreen.MainMenu);
    public Observable<string> ScoreText { get; } = new Observable<string>("0");
    public Observable<string> HighScoreText { get; } = new Observable<string>("0");
    public Observable<bool> PauseEnabled { get; } = new Observable<bool>(false);
    public Observable<bool> Muted { get; } = new Observable<bool>(false);

    public GameUiViewModel(
        IGameSignals signals,
        IGameCommands commands,
        IUiSound sound,
        IMuteSwitch mute,
        IScoreEvents score,
        ScoreModel scoreModel)
    {
        this.signals = signals;
        this.commands = commands;
        this.sound = sound;
        this.mute = mute;
        this.score = score;
        this.scoreModel = scoreModel;

        ScoreText.Value = scoreModel.Score.ToString();
        HighScoreText.Value = scoreModel.HighScore.ToString();
        Muted.Value = mute.IsMuted;

        signals.RunStarted += OnRunStarted;
        signals.RunLost += OnRunLost;
        score.CheckpointsChanged += OnCheckpointsChanged;
        score.RunReset += OnRunReset;
        scoreModel.ScoreChanged += OnScoreChanged;
        scoreModel.HighScoreChanged += OnHighScoreChanged;
    }

    public void Dispose()
    {
        signals.RunStarted -= OnRunStarted;
        signals.RunLost -= OnRunLost;
        score.CheckpointsChanged -= OnCheckpointsChanged;
        score.RunReset -= OnRunReset;
        scoreModel.ScoreChanged -= OnScoreChanged;
        scoreModel.HighScoreChanged -= OnHighScoreChanged;
    }

    #region Score
    private void OnCheckpointsChanged(int checkpoints) => scoreModel.SetScore(checkpoints);

    // a run ended by respawning or restarting: keep its score if it was the best
    private void OnRunReset(int finalCheckpoints) => scoreModel.Submit(finalCheckpoints);

    private void OnScoreChanged(int score) => ScoreText.Value = score.ToString();

    private void OnHighScoreChanged(int score) => HighScoreText.Value = score.ToString();
    #endregion

    #region Commands
    public void Pause()
    {
        if (Screen.Value != UiScreen.Playing) return;
        commands.Pause();
        Screen.Value = UiScreen.Paused;
        sound.Play(EType_UI_SFX.Icons);
    }

    public void Continue()
    {
        if (Screen.Value != UiScreen.Paused) return;
        commands.Continue();
        Screen.Value = UiScreen.Playing;
        sound.Play(EType_UI_SFX.Start_Button);
    }

    public void Restart()
    {
        if (Screen.Value != UiScreen.Lost) return;
        commands.Restart();
        Screen.Value = UiScreen.MainMenu;
        sound.Play(EType_UI_SFX.Start_Button);
    }

    public void OpenSettings()
    {
        if (Screen.Value != UiScreen.Paused) return;
        Screen.Value = UiScreen.Settings;
        sound.Play(EType_UI_SFX.Icons);
    }

    public void ToggleMute()
    {
        mute.Toggle();
        Muted.Value = mute.IsMuted;
        // a click that mutes is silent anyway; one that unmutes confirms the sound is back
        if (!mute.IsMuted)
            sound.Play(EType_UI_SFX.Audio_Button_On);
    }
    #endregion

    #region Game signals
    private void OnRunStarted()
    {
        // the first tap after every spawn reports a start; only menus and live play react
        if (Screen.Value != UiScreen.MainMenu && Screen.Value != UiScreen.Playing) return;

        scoreModel.SetScore(0);
        PauseEnabled.Value = true;
        Screen.Value = UiScreen.Playing;
    }

    private void OnRunLost()
    {
        // losing ends the run too, so its score counts for the best score
        scoreModel.Submit(score.Checkpoints);
        PauseEnabled.Value = false;
        Screen.Value = UiScreen.Lost;
    }
    #endregion
}
