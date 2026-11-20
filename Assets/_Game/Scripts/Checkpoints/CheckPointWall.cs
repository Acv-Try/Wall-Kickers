using TMPro;
using UnityEngine;

/// <summary>The wall at the end of a level. Landing on it (or skipping past it) is a checkpoint.</summary>
public class CheckpointWall : MonoBehaviour, IInjectable<IScoreReports>, IInjectable<IScoreEvents>
{
    [SerializeField] private Level parentLevel;
    [SerializeField] private TextMeshProUGUI checkpointText;
    [SerializeField] private Animator animator;

    private static string animationName = "PlayerIsOn";
    bool inactive = false;
    private IScoreReports score;
    private IScoreEvents scoreEvents;

    // called by the level spawner right after this wall is created
    public void Inject(IScoreReports service) => score = service;

    public void Inject(IScoreEvents service)
    {
        if (scoreEvents != null) scoreEvents.RunReset -= OnRunReset;
        scoreEvents = service;
        scoreEvents.RunReset += OnRunReset;
    }

    private void OnDestroy()
    {
        if (scoreEvents != null) scoreEvents.RunReset -= OnRunReset;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (inactive) return;
        if (!collision.collider.CompareTag("Player")) return;

        Complete();
    }
    public void SetCheckPointText(int value) => checkpointText.text = value.ToString();

    private void OnRunReset(int finalCheckpoints) => inactive = false;

    public void CompleteViaSkip()
    {
        if (inactive) return;
        Complete();
    }
    private void Complete()
    {
        parentLevel.IncreaseCount();
        score.ReportCheckpoint();
        animator.SetTrigger(animationName);
        inactive = true;
    }
}
