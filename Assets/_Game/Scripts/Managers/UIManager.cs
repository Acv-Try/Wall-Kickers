using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// The view of the in-game UI. It owns the scene references (buttons, texts, animations),
/// forwards clicks to GameUiViewModel and renders whatever the view model exposes.
/// GameInstaller hands in the game flow; the view model is built from it in Initialize.
/// </summary>
public class UIManager : MonoBehaviour, IUiLifecycle
{
    [SerializeField] UIAnimations UIAnimations;

    [SerializeField]
    private Button
       B_Pause,
        B_PlayPauseMenu,
        B_PlayLoseMenu,
        B_Settings_PauseMenu,
        B_CloseSettings_PauseMenu,
        B_Mute;
    [SerializeField] private TextMeshProUGUI TMP_Score, TMP_HighestScore;

    private GameUiViewModel viewModel;
    private IGameSignals gameSignals;
    private IGameCommands gameCommands;
    private IScoreEvents scoreEvents;
    private IUiSound uiSound;
    private IMuteSwitch muteSwitch;
    private UiScreen shownScreen = UiScreen.MainMenu;
    private readonly System.Collections.Generic.List<(Button button, UnityAction action)> clickBindings = new();

    private void OnDestroy()
    {
        Teardown();
    }

    public void Construct(IGameSignals signals, IGameCommands commands, IScoreEvents score, IUiSound sound, IMuteSwitch mute)
    {
        gameSignals = signals;
        gameCommands = commands;
        scoreEvents = score;
        uiSound = sound;
        muteSwitch = mute;
    }

    public void Initialize()
    {
        Teardown();

        if (gameSignals == null || gameCommands == null || scoreEvents == null || uiSound == null || muteSwitch == null)
        {
            Debug.LogError("UIManager has no game flow. Add a GameInstaller component to the scene.", this);
            return;
        }

        viewModel = new GameUiViewModel(
            gameSignals,
            gameCommands,
            uiSound,
            muteSwitch,
            scoreEvents,
            new ScoreModel(new PlayerPrefsHighScoreStore()));

        shownScreen = UiScreen.MainMenu;
        UIAnimations.OnGameLaunch();

        viewModel.ScoreText.Bind(OnScoreText);
        viewModel.HighScoreText.Bind(OnHighScoreText);
        viewModel.PauseEnabled.Bind(OnPauseEnabled);
        viewModel.Muted.Bind(UIAnimations.ShowMuted);
        viewModel.Screen.Changed += OnScreenChanged;

        BindClick(B_Pause, viewModel.Pause);
        BindClick(B_PlayPauseMenu, viewModel.Continue);
        BindClick(B_PlayLoseMenu, viewModel.Restart);
        BindClick(B_CloseSettings_PauseMenu, viewModel.OpenSettings);
        BindClick(B_Mute, viewModel.ToggleMute);
    }

    #region Binding
    private void BindClick(Button button, UnityAction action)
    {
        button.onClick.AddListener(action);
        clickBindings.Add((button, action));
    }

    private void Teardown()
    {
        foreach (var (button, action) in clickBindings)
        {
            if (button != null)
                button.onClick.RemoveListener(action);
        }
        clickBindings.Clear();

        if (viewModel != null)
        {
            viewModel.ScoreText.Unbind(OnScoreText);
            viewModel.HighScoreText.Unbind(OnHighScoreText);
            viewModel.PauseEnabled.Unbind(OnPauseEnabled);
            viewModel.Muted.Unbind(UIAnimations.ShowMuted);
            viewModel.Screen.Changed -= OnScreenChanged;
            viewModel.Dispose();
            viewModel = null;
        }
    }

    private void OnScoreText(string text) => TMP_Score.text = text;
    private void OnHighScoreText(string text) => TMP_HighestScore.text = text;
    private void OnPauseEnabled(bool enabled) => B_Pause.interactable = enabled;

    private void OnScreenChanged(UiScreen screen)
    {
        UiScreen previous = shownScreen;
        shownScreen = screen;

        switch (screen)
        {
            case UiScreen.Playing when previous == UiScreen.MainMenu:
                UIAnimations.OnStart();
                break;
            case UiScreen.Playing when previous == UiScreen.Paused:
                UIAnimations.OnContinue();
                break;
            case UiScreen.Paused:
                UIAnimations.OnPause();
                break;
            case UiScreen.Settings:
                UIAnimations.OpenSettingsFromPauseMenu();
                break;
            case UiScreen.Lost:
                UIAnimations.OnLose();
                break;
            case UiScreen.MainMenu:
                UIAnimations.OnRestart();
                break;
        }
    }
    #endregion
}
