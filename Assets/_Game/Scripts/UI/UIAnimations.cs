using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays the screen transitions: which panels slide in or out and how the backgrounds fade
/// for each screen. The fading, the tap-hint blink and the mute icon live in their own
/// small classes (UI/Animation); this component keeps the scene references and the order
/// of the steps.
/// </summary>
public class UIAnimations : MonoBehaviour
{
    [SerializeField] private Image tapImage;
    [SerializeField] private Sprite tapSprite1;
    [SerializeField] private Sprite tapSprite2;
    [SerializeField] private Image muteImage;
    [SerializeField] private Sprite muteSpriteActive;
    [SerializeField] private Sprite muteSpriteDisabled;
    [SerializeField] private float switchTime = 1f;
    [SerializeField]
    private UIPanelSlider
        P_Logo,
        P_Cup,
        P_ScoreCount,
        P_CollectedCoinInfo,
        P_PauseButton,
        P_MainMenu,
        P_PauseMenu,
        P_SettingsMenu,
        P_LoseMenu;
    [SerializeField] private GameObject startBackground, midGameBackground, P_Top, P_Bottom;
    [SerializeField] private float fadeDuration = 0.3f;
    [Tooltip("How long the start background is on screen when the app launches, its fade-out included (the original game shows it about 3 s).")]
    [SerializeField, Min(0f)] private float launchBackgroundSeconds = 3f;

    private BackgroundFader fader;
    private TapHintBlinker tapHint;
    private MuteIcon muteIcon;

    private Image startBackgroundImage, midGameBackgroundImage;
    private Coroutine onStartRoutine, onLoseRoutine, onRestartRoutine;

    private void Awake()
    {
        fader = new BackgroundFader(this, fadeDuration);
        tapHint = new TapHintBlinker(this, tapImage, tapSprite1, tapSprite2, switchTime);
        muteIcon = new MuteIcon(muteImage, muteSpriteActive, muteSpriteDisabled);
    }

    public void ShowMuted(bool muted) => muteIcon.Show(muted);

    public void OnGameLaunch()
    {
        startBackgroundImage = startBackground.GetComponent<Image>();
        midGameBackgroundImage = midGameBackground.GetComponent<Image>();

        Replace(ref onStartRoutine, OnStartRoutine(startBackgroundImage));
        tapHint.Start();
    }

    public void OnStart()
    {
        // The run is starting, so any menu transition still going must end now. A restart
        // routine that outlives the first tap would bring the main menu, and its pointer,
        // back in the middle of the run.
        StopTransitions();
        BackgroundFader.Hide(startBackground, startBackgroundImage);
        BackgroundFader.Hide(midGameBackground, midGameBackgroundImage);

        P_Logo.Hide();
        P_MainMenu.Hide();
        P_LoseMenu.Hide();

        P_Cup.Show();
        P_ScoreCount.Show();
        P_PauseButton.Show();
    }

    public void OnLose()
    {
        P_PauseButton.Hide();
        startBackground?.SetActive(true);
        Replace(ref onLoseRoutine, OnLoseRoutine());
    }

    public void OnRestart()
    {
        startBackground.SetActive(true);
        P_Logo.Show();
        P_Cup.Hide();
        P_ScoreCount.Hide();
        P_PauseButton.Hide();
        Replace(ref onRestartRoutine, OnRestartRoutine());
    }

    public void OnPause()
    {
        startBackground.SetActive(true);
        P_PauseMenu.gameObject.SetActive(true);
        fader.FadeGuarded(midGameBackgroundImage, 0.3f);
        P_PauseButton.Hide();
        P_PauseMenu.Show();
    }

    public void OnContinue()
    {
        fader.FadeGuarded(midGameBackgroundImage, 0f);
        startBackground.SetActive(false);
        P_PauseMenu.Hide();
        P_PauseButton.Show();
    }

    public void OpenSettingsFromPauseMenu()
    {
        P_PauseMenu.Hide();
        P_ScoreCount.Hide();
        P_Cup.Hide();
        P_SettingsMenu.Show();
    }

    public void OpenPauseMenuAndCloseSettingsMenu()
    {
        P_SettingsMenu.Hide();
        P_PauseMenu.Show();
        P_ScoreCount.Show();
        P_Cup.Show();
    }

    // StopAllCoroutines also ends the fades and the blink that the helpers started on this behaviour
    private void StopTransitions()
    {
        StopAllCoroutines();
        tapHint.Forget();
        fader.ForgetGuardedFade();
        onStartRoutine = null;
        onLoseRoutine = null;
        onRestartRoutine = null;
    }

    // starts the sequence, ending the previous run of the same sequence first
    private void Replace(ref Coroutine routine, IEnumerator sequence)
    {
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(sequence);
    }

    private void ShowInitialConditions()
    {
        startBackground.SetActive(true);
        P_Logo.gameObject.SetActive(true);
        P_MainMenu.gameObject.SetActive(true);

        midGameBackground.SetActive(false);

        P_Cup.Hide();
        P_ScoreCount.Hide();
        P_PauseButton.Hide();

        P_Logo.Show();
        P_MainMenu.Show();
    }

    private IEnumerator OnStartRoutine(Image background)
    {
        ShowInitialConditions();
        background.color = new Color(background.color.r, background.color.g, background.color.b, 1f);

        // The first frame after the scene loads can take longer than the whole fade, so the
        // timing starts once that frame is drawn; otherwise the background is gone unseen.
        yield return null;
        float hold = Mathf.Max(0f, launchBackgroundSeconds - fadeDuration);
        if (hold > 0f)
            yield return new WaitForSecondsRealtime(hold);

        // then the background fades from fully shown to nothing
        yield return StartCoroutine(fader.Fade(background, 0f));
    }

    private IEnumerator OnRestartRoutine()
    {
        // the background goes orange and back to invisible
        yield return StartCoroutine(fader.Fade(startBackgroundImage, 1f));
        StartCoroutine(fader.Fade(midGameBackgroundImage, 0));
        P_LoseMenu.Hide();
        yield return new WaitForSeconds(0.8f);
        yield return StartCoroutine(fader.Fade(startBackgroundImage, 0f));
        P_MainMenu.Show();
        // the first tap of the last run stopped the blink, so the menu's tap hint needs it again
        tapHint.Start();
    }

    private IEnumerator OnLoseRoutine()
    {
        yield return StartCoroutine(fader.Fade(midGameBackgroundImage, 0.3f));
        yield return new WaitForSecondsRealtime(0.2f);
        P_LoseMenu.Show();
    }
}
