using UnityEngine;

/// <summary>
/// The composition root: the one place that creates the game's services and hands them
/// to the objects that need them. Nothing else should build a service or look one up.
/// Runs before every other script so the services exist before any Awake uses them.
/// Leave a reference empty and it is found in the scene.
/// </summary>
[DefaultExecutionOrder(-10000)]
public sealed class GameInstaller : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private LevelManager levelManager;
    [SerializeField] private LevelGenerator levelGenerator;
    [SerializeField] private PlayerSpawner playerSpawner;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private CameraManager cameraManager;
    [SerializeField] private CameraBox cameraBox;

    private void Awake()
    {
        if (audioManager == null) audioManager = FindInScene<AudioManager>();
        if (cameraManager == null) cameraManager = FindInScene<CameraManager>();
        if (cameraBox == null) cameraBox = FindInScene<CameraBox>();
        if (gameManager == null) gameManager = FindInScene<GameManager>();
        if (uiManager == null) uiManager = FindInScene<UIManager>();
        if (levelManager == null) levelManager = FindInScene<LevelManager>();
        if (levelGenerator == null) levelGenerator = FindInScene<LevelGenerator>();
        if (playerSpawner == null) playerSpawner = FindInScene<PlayerSpawner>();

        Application.targetFrameRate = 60;

        // services
        GameConfig config = gameManager.Config;
        var rules = new RunRules(config.progressSaveCheckpoint, config.maxDeathsBeforeFullRestart);
        var clock = new UnityGameClock();
        clock.SetPaused(false); // a scene loaded while paused must not start frozen

        var gameFlow = new GameFlow(rules, clock);
        var playerTracker = new PlayerTracker();
        var scoreService = new ScoreService();
        var coinWallet = new CoinWallet();
        var soundMute = new SoundMute(new PlayerPrefsMuteStore(), AudioManager.SetMuted);

        // what spawned objects (levels, the player) can ask for
        var spawnInitializer = new SpawnInitializer()
            .Provide<IGameFlowEvents>(gameFlow)
            .Provide<IGameFlowReports>(gameFlow)
            .Provide<IPlayerReports>(playerTracker)
            .Provide<IScoreReports>(scoreService)
            .Provide<IScoreEvents>(scoreService)
            .Provide<ISfxPlayer>(audioManager)
            .Provide<ICoinWallet>(coinWallet)
            .Provide<ICameraRig>(cameraManager);

        // scene objects
        cameraBox.Construct(cameraManager);
        cameraManager.Construct(cameraBox, cameraBox);
        playerSpawner.Construct(spawnInitializer, playerTracker);
        levelGenerator.Construct(spawnInitializer);
        levelManager.Construct(levelGenerator, playerTracker, scoreService, new UnityRandomSource());
        gameManager.Construct(gameFlow, gameFlow, playerSpawner, playerTracker, scoreService, scoreService, levelManager, uiManager, cameraManager);
        uiManager.Construct(gameFlow, gameFlow, scoreService, new SfxUiSound(audioManager), soundMute);
    }

    private static T FindInScene<T>() where T : Object
    {
        T found = FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if (found == null)
            Debug.LogError($"GameInstaller could not find a {typeof(T).Name} in the scene.");
        return found;
    }
}
