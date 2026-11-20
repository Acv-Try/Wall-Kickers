using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Approximate "can the player get from wall A to wall B" check. It launches simulated jumps
/// from both sides of a wall using the real PlayerJumpMotor, with and without holding and with
/// one backflip, and sees which other walls the player rectangle touches. It ignores the bush,
/// hazards and moving parts, so treat the result as a hint, not a proof.
/// </summary>
public static class JumpReachability
{
    public struct Box
    {
        public Rect rect;
        public bool simple;
        public string label;
    }

    private const float Dt = 0.02f;
    private const float MaxTime = 3f;
    private const float Touch = 0.06f;
    private static readonly float[] BackflipTimes = { -1f, 0.15f, 0.3f, 0.5f, 0.75f };

    /// <summary>reach[a][b] is true when a simulated jump from a touches b.</summary>
    public static bool[][] Compute(IList<Box> boxes, PlayerMovementConfig config, Vector2 playerHalf)
    {
        var reach = new bool[boxes.Count][];
        for (int a = 0; a < boxes.Count; a++)
        {
            reach[a] = new bool[boxes.Count];
            if (!boxes[a].simple) continue;
            SimulateFrom(a, boxes, config, playerHalf, reach[a]);
        }
        return reach;
    }

    private static void SimulateFrom(int a, IList<Box> boxes, PlayerMovementConfig cfg, Vector2 half, bool[] hit)
    {
        Rect wall = boxes[a].rect;
        float yMin = wall.yMin + half.y;
        float yMax = Mathf.Max(yMin, wall.yMax - half.y);

        for (float y0 = yMin; y0 <= yMax + 0.001f; y0 += 0.6f)
        {
            foreach (sbyte side in new sbyte[] { -1, 1 })
            {
                float x0 = side < 0 ? wall.xMin - half.x : wall.xMax + half.x;
                foreach (float hold1 in new[] { 0f, cfg.holdTime * 0.5f, cfg.holdTime })
                foreach (float tb in BackflipTimes)
                foreach (float hold2 in tb < 0f ? new[] { 0f } : new[] { 0f, cfg.holdTime })
                    Run(a, boxes, cfg, half, new Vector2(x0, y0), side, hold1, tb, hold2, hit);
            }
        }
    }

    private static void Run(int a, IList<Box> boxes, PlayerMovementConfig cfg, Vector2 half,
        Vector2 start, sbyte side, float hold1, float backflipAt, float hold2, bool[] hit)
    {
        var motor = new PlayerJumpMotor(cfg);
        Vector2 v = motor.Launch(side);
        Vector2 pos = start;
        bool flipped = false;

        for (float t = 0f; t < MaxTime; t += Dt)
        {
            if (!flipped && backflipAt >= 0f && t >= backflipAt)
            {
                sbyte travel = (sbyte)(v.x > 0f ? 1 : -1);
                v = motor.Launch((sbyte)-travel);
                flipped = true;
            }

            bool holding = flipped ? t - backflipAt < hold2 : t < hold1;
            v = motor.Step(v, Dt, holding);
            pos += v * Dt;

            if (pos.y < start.y - 25f) return;

            var player = new Rect(pos - half, half * 2f);
            for (int b = 0; b < boxes.Count; b++)
            {
                if (b == a || hit[b]) continue;
                Rect r = boxes[b].rect;
                r.xMin -= Touch; r.xMax += Touch; r.yMin -= Touch; r.yMax += Touch;
                if (player.Overlaps(r)) hit[b] = true;
            }
        }
    }
}
