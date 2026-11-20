using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fades a full-screen background image to a target alpha. Runs on the given MonoBehaviour,
/// so stopping that behaviour's coroutines also stops the fades.
/// </summary>
public sealed class BackgroundFader
{
    private readonly MonoBehaviour runner;
    private readonly float duration;
    private Coroutine guardedFade;

    public BackgroundFader(MonoBehaviour runner, float duration)
    {
        this.runner = runner;
        this.duration = duration;
    }

    /// <summary>Starts a fade unless one started by FadeGuarded is still running.</summary>
    public void FadeGuarded(Image background, float targetAlpha)
    {
        if (guardedFade == null)
            guardedFade = runner.StartCoroutine(Fade(background, targetAlpha));
    }

    /// <summary>Forgets the guarded fade, for when the runner's coroutines were all stopped.</summary>
    public void ForgetGuardedFade() => guardedFade = null;

    public IEnumerator Fade(Image background, float targetAlpha)
    {
        background.gameObject?.SetActive(true);
        Color startColor = background.color;
        Color targetColor = new Color(startColor.r, startColor.g, startColor.b, targetAlpha);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            background.color = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }

        background.color = targetColor;
        if (targetAlpha == 0f)
            background.gameObject.SetActive(false);
        guardedFade = null;
    }

    /// <summary>Makes the background invisible at once and switches it off.</summary>
    public static void Hide(GameObject background, Image image)
    {
        if (image != null)
            image.color = new Color(image.color.r, image.color.g, image.color.b, 0f);
        if (background != null)
            background.SetActive(false);
    }
}
