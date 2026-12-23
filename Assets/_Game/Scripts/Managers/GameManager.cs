using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Carries out what the game flow decides: sets the scene up, respawns the player and
/// rebuilds the levels for a new run. The rules themselves (pause, when a death ends
/// the run) live in GameFlow, which GameInstaller hands in through Construct.
/// </summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private GameConfig gameConfig;
    private int lastFailIndex = -1;
    private Coroutine respawnCoroutine;

    private IGameFlowEvents flow;
    private IGameFlowReports reports;
    private IPlayerSpawner playerSpawner;
    private IPlayerEvents player;
    private IScoreEvents score;
    private IScoreControl scoreControl;
    private ILevelSource levels;
    private IUiLifecycle ui;
    private ICameraControl cameraControl;


    public GameConfig Config => gameConfig;

    public void Construct(
        IGameFlowEvents flow,
        IGameFlowReports reports,
        IPlayerSpawner playerSpawner,
        IPlayerEvents player,
        IScoreEvents score,
        IScoreControl scoreControl,
        ILevelSource levels,
        IUiLifecycle ui,
        ICameraControl cameraControl)
    {
        Unsubscribe();
        this.flow = flow;
        this.reports = reports;
        this.playerSpawner = playerSpawner;
        this.player = player;
        this.score = score;
        this.scoreControl = scoreControl;
        this.levels = levels;
        this.ui = ui;
        this.cameraControl = cameraControl;
        flow.RespawnRequested += ReplayGame;
        flow.RestartRequested += RestartRun;
        flow.RunLost += OnRunLost;
        player.Died += OnDeath;
    }

    #region Singleton
    private void Awake()
    {

        if (flow == null)
            Debug.LogError("GameManager has no game flow. Add a GameInstaller component to the scene.", this);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {

        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unsubscribe();
    }
    #endregion

    private void Unsubscribe()
    {
        if (flow == null) return;
        flow.RespawnRequested -= ReplayGame;
        flow.RestartRequested -= RestartRun;
        flow.RunLost -= OnRunLost;
        player.Died -= OnDeath;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartRun(levels.Build());
        ui.Initialize();
    }

    // the player and the camera begin at the first level of the run
    private void StartRun(LevelStart start)
    {
        playerSpawner.SpawnAt(start.SpawnPosition);

        cameraControl.Initialize(
            start.CameraCenter,
            start.CameraLeftOffset,
            start.CameraRightOffset,
            player.Current);
    }

    // the next run starts with the level the player failed on in the second slot
    private void OnRunLost() => lastFailIndex = levels.RegularLevelIndexAtCheckpoints(score.Checkpoints);

    public void OnDeath()
    {
        cameraControl.PlayerDied();
        // the flow answers with RespawnRequested, or tells the UI the run is lost
        reports?.ReportPlayerDeath(score.Checkpoints);
    }

    public void ReplayGame()
    {
       if(respawnCoroutine != null)
        {
            StopCoroutine(respawnCoroutine);
            respawnCoroutine = null;
        }
        respawnCoroutine = StartCoroutine(RespawnDelay());
    }
    public void RestartRun()
    {
        scoreControl.ResetRun();
        StartRun(levels.Build(lastFailIndex));
        cameraControl.Replay(player.Current);
        lastFailIndex = -1;
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene(0);
    }
    private IEnumerator RespawnDelay()
    {
        // saves the run's score, shows 0 and arms every checkpoint again
        scoreControl.ResetRun();
        yield return new WaitForSeconds(0.8f);
        playerSpawner.Respawn();
        cameraControl.Replay(player.Current);
        respawnCoroutine = null;
        reports.ReportRespawned();
    }
}
