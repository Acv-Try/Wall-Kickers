using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Swaps the tap hint between two sprites on a timer.</summary>
public sealed class TapHintBlinker
{
    private readonly MonoBehaviour runner;
    private readonly Image image;
    private readonly Sprite first;
    private readonly Sprite second;
    private readonly float switchTime;

    private Coroutine routine;
    private bool showFirst = true;

    public TapHintBlinker(MonoBehaviour runner, Image image, Sprite first, Sprite second, float switchTime)
    {
        this.runner = runner;
        this.image = image;
        this.first = first;
        this.second = second;
        this.switchTime = switchTime;
    }

    public void Start()
    {
        Stop();
        showFirst = true; // every showing begins on the first frame
        routine = runner.StartCoroutine(Blink());
    }

    /// <summary>Forgets the routine, for when the runner's coroutines were all stopped.</summary>
    public void Forget() => routine = null;

    private void Stop()
    {
        if (routine == null) return;
        runner.StopCoroutine(routine);
        routine = null;
    }

    private IEnumerator Blink()
    {
        while (true)
        {
            image.sprite = showFirst ? first : second;
            showFirst = !showFirst;
            yield return new WaitForSeconds(switchTime);
        }
    }
}
