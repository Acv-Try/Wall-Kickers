using UnityEngine;
using System.Collections;
using System.Collections.Generic;
public class MovingObstacle : MonoBehaviour, IReversibleMover
{

    [SerializeField] Transform[] waypoints;
    [SerializeField] float speed = 2f;
    [SerializeField] float WaitTime = 1f;
    [SerializeField] bool StopOnFirstAndOnLastPoint = true;
    [SerializeField] bool MoveByCurve = false;
    [Tooltip("Start at the last waypoint and move back towards the first. The workbench sets this.")]
    [SerializeField] bool reversed;

    Rigidbody2D rb;

    int currentWaypoint = 0;

    public bool Reversed { get => reversed; set => reversed = value; }

    public Vector2 TravelDirection => waypoints == null || waypoints.Length < 2
        ? Vector2.zero
        : (Vector2)(waypoints[waypoints.Length - 1].position - waypoints[0].position);
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        if (MoveByCurve && waypoints.Length >= 3)
        {
            GenerateCurvePoints();
        }
        else
        {
            foreach (Transform waypoint in waypoints)
            {
                Points.Add(waypoint.position);
            }
        }

        // the same path walked from the other end: start on its last point
        if (reversed && Points.Count > 0)
        {
            Points.Reverse();
            rb.position = Points[0];
            transform.position = Points[0];
        }
    }

    void FixedUpdate()
    {
        if (waypoints.Length == 0) return;
        MovePlatform();
    }

    bool IsMovingForward = true;
    void MovePlatform()
    {
        Vector2 target = Points[currentWaypoint];

        if (!IsWaiting)
        {
            rb.MovePosition((target - rb.position).normalized * speed * Time.deltaTime + rb.position);

            if (Vector2.Distance(transform.position, target) < 0.05f)
            {
                if (StopOnFirstAndOnLastPoint)
                {
                    if (target == Points[Points.Count - 1] || target == Points[0])
                    {

                        IsWaiting = true;
                        StartCoroutine(StopAndWait());

                        if (target == Points[Points.Count - 1])
                        {
                            IsMovingForward = false;
                        }
                        else
                        {
                            IsMovingForward = true;
                        }
                    }

                    if (IsMovingForward)
                    {
                        currentWaypoint++;
                    }
                    else
                    {
                        currentWaypoint--;
                    }

                }
                else
                {
                    if (currentWaypoint == Points.Count - 1)
                    {
                        currentWaypoint = 0;
                    }
                    else
                    {
                        currentWaypoint++;
                    }
                }

            }
        }
    }
    bool IsWaiting = false;
    IEnumerator StopAndWait()
    {
        float originalSpeed = speed;
        speed = 0f;
        IsWaiting = true;
        rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(WaitTime);
        speed = originalSpeed;
        IsWaiting = false;
    }

    public List<Vector2> Points = new List<Vector2>();

    const int CurveResolution = 25;

    bool HasCurve => MoveByCurve && waypoints.Length >= 3;

    Vector2 CurvePoint(float t) =>
        Mathf.Pow(1 - t, 2) * (Vector2)waypoints[0].position +
        2 * (1 - t) * t * (Vector2)waypoints[1].position +
        Mathf.Pow(t, 2) * (Vector2)waypoints[2].position;

    public void GetPath(List<Vector2> points)
    {
        if (waypoints == null) return;
        if (HasCurve)
        {
            for (int i = 0; i <= CurveResolution; i++)
                points.Add(CurvePoint(i / (float)CurveResolution));
        }
        else
        {
            foreach (Transform waypoint in waypoints)
                points.Add(waypoint.position);
        }
    }

    void GenerateCurvePoints()
    {
        Points.Clear();

        for (int i = 0; i <= CurveResolution; i++)
            Points.Add(CurvePoint(i / (float)CurveResolution));
    }

}
