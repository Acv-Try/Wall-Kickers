using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
public class MovingByTrajectory : MonoBehaviour, IReversibleMover
{
     [SerializeField] private SplineContainer spline;
    [SerializeField] private Rigidbody2D rb_mov;
    [SerializeField] private float coolDownTime;
    [SerializeField] private float speed;
    [Tooltip("Start at the far end of the path and move back towards the near end. The workbench sets this.")]
    [SerializeField] private bool reversed;
    float t = 0f;
    int dir = 1;
    bool isCooldown;

    public bool Reversed { get => reversed; set => reversed = value; }

    public Vector2 TravelDirection => spline == null ? Vector2.zero : (Vector2)(Vector3)(spline.EvaluatePosition(1f) - spline.EvaluatePosition(0f));

    private const int PathSamples = 40;

    public void GetPath(List<Vector2> points)
    {
        if (spline == null) return;
        for (int i = 0; i <= PathSamples; i++)
            points.Add((Vector3)spline.EvaluatePosition(i / (float)PathSamples));
    }

    void Start()
    {
        if (!reversed) return;
        t = 1f;
        dir = -1;
        transform.position = spline.EvaluatePosition(Mathf.SmoothStep(0f, 1f, t));
    }

    void Update()
    {
        if (isCooldown) return;

        t += dir * speed * Time.deltaTime;

        if (t >= 1f)
        {
            t = 1f;
            dir = -1;
            StartCoroutine(CoolDown());
        }
        else if (t <= 0f)
        {
            t = 0f;
            dir = 1;
            StartCoroutine(CoolDown());
        }

        float easedT = Mathf.SmoothStep(0f, 1f, t);

        Vector3 pos = spline.EvaluatePosition(easedT);

        transform.position = pos;
    }

    IEnumerator CoolDown()
    {
        isCooldown = true;
        yield return new WaitForSeconds(coolDownTime);
        isCooldown = false;
    }
}
