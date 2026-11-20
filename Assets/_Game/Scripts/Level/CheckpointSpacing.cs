/// <summary>
/// Computes where evenly spaced score checkpoints go between a level's bottom and top.
/// The first sits one bottom margin above the bottom, the last one top margin below the top,
/// which is where the end wall (the final checkpoint) stands.
/// </summary>
public static class CheckpointSpacing
{
    public static float[] Heights(float bottom, float top, float bottomMargin, float topMargin, int count)
    {
        var heights = new float[count];
        if (count == 0) return heights;

        float first = bottom + bottomMargin;
        float last = top - topMargin;

        if (count == 1)
        {
            heights[0] = (first + last) * 0.5f;
            return heights;
        }

        float step = (last - first) / (count - 1);
        for (int i = 0; i < count; i++)
            heights[i] = first + step * i;

        return heights;
    }
}
