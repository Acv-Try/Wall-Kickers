using UnityEngine;

/// <summary>A score trigger inside a level. Reports to the score once per run.</summary>
public class Checkpoint : MonoBehaviour, IInjectable<IScoreReports>, IInjectable<IScoreEvents>
{
    Level parentLevel;
    bool inactive = false;
    private IScoreReports score;
    private IScoreEvents scoreEvents;

    // called by the level spawner right after this checkpoint is created
    public void Inject(IScoreReports service) => score = service;

    public void Inject(IScoreEvents service)
    {
        if (scoreEvents != null) scoreEvents.RunReset -= OnRunReset;
        scoreEvents = service;
        scoreEvents.RunReset += OnRunReset;
    }

    private void Start()
    {
        parentLevel = GetComponentInParent<Level>();
    }

    private void OnDestroy()
    {
        if (scoreEvents != null) scoreEvents.RunReset -= OnRunReset;
    }

    private void OnTriggerEnter2D(Collider2D collider)
    {
        if (inactive) return;
        if (!collider.CompareTag("Player")) return;

        score.ReportCheckpoint();
        parentLevel.IncreaseCount();

        inactive = true;
    }

    private void OnRunReset(int finalCheckpoints) => inactive = false;
}
