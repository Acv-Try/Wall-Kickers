/// <summary>Random numbers from Unity's generator.</summary>
public sealed class UnityRandomSource : IRandomSource
{
    public int Range(int minInclusive, int maxExclusive) => UnityEngine.Random.Range(minInclusive, maxExclusive);
}
