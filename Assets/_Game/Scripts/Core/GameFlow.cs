using System;

/// <summary>
/// The state of one run: waiting for the first tap, playing, paused, respawning, lost.
/// Plain C#, created once per scene by GameInstaller and handed to whoever needs it.
/// Replaces the static UIEvents bus and the flow rules that lived in GameManager.
/// </summary>
public sealed class GameFlow : IGameFlowEvents, IGameFlowReports, IGameSignals, IGameCommands
{
    private readonly RunRules rules;
    private readonly IGameClock clock;

    private GamePhase phaseBeforePause;
    private int deathsThisRun;

    public GamePhase Phase { get; private set; } = GamePhase.Ready;

    public event Action RunStarted;
    public event Action RunLost;
    public event Action RespawnRequested;
    public event Action Respawned;
    public event Action RestartRequested;

    public GameFlow(RunRules rules, IGameClock clock)
    {
        this.rules = rules;
        this.clock = clock;
    }

    #region Reports from the game
    public void ReportFirstTouch()
    {
        if (Phase != GamePhase.Ready) return;

        Phase = GamePhase.Playing;
        RunStarted?.Invoke();
    }

    public void ReportPlayerDeath(int checkpointsReached)
    {
        if (Phase != GamePhase.Ready && Phase != GamePhase.Playing) return;

        if (checkpointsReached >= rules.ProgressSaveCheckpoint)
        {
            Lose();
            return;
        }

        deathsThisRun++;
        if (deathsThisRun >= rules.MaxDeathsBeforeFullRestart)
        {
            Lose();
            return;
        }

        Phase = GamePhase.Respawning;
        RespawnRequested?.Invoke();
    }

    public void ReportRespawned()
    {
        if (Phase != GamePhase.Respawning) return;

        Phase = GamePhase.Ready;
        Respawned?.Invoke();
    }
    #endregion

    #region Commands from the UI
    public void Pause()
    {
        if (Phase == GamePhase.Paused || Phase == GamePhase.Lost) return;

        phaseBeforePause = Phase;
        Phase = GamePhase.Paused;
        clock.SetPaused(true);
    }

    public void Continue()
    {
        if (Phase != GamePhase.Paused) return;

        Phase = phaseBeforePause;
        clock.SetPaused(false);
    }

    public void Restart()
    {
        if (Phase != GamePhase.Lost) return;

        deathsThisRun = 0;
        Phase = GamePhase.Ready;
        RestartRequested?.Invoke();
    }
    #endregion

    private void Lose()
    {
        Phase = GamePhase.Lost;
        RunLost?.Invoke();
    }
}
