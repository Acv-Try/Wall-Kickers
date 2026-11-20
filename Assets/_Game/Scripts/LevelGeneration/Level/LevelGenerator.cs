using UnityEngine;

public class LevelGenerator : MonoBehaviour
{
    [SerializeField] private BackgroundGenerator backgroundGenerator;
    private ISpawnInitializer spawnInitializer;

    public void Construct(ISpawnInitializer spawnInitializer) => this.spawnInitializer = spawnInitializer;

    public Level SpawnLevel(Level level, Vector3Int origin)
    {
        backgroundGenerator.Paint(level, origin);

        Vector3 worldOrigin = backgroundGenerator.CellToWorld(origin) + level.SpawnOffset;

        Level instance = Instantiate(
            level,
            worldOrigin,
            Quaternion.identity,
            transform
        );
        instance.Origin = origin;
        spawnInitializer?.Initialize(instance.gameObject);

        return instance;
    }

    public void RemoveLevel(Level level)
    {
        backgroundGenerator.Remove(level);
        Destroy(level.gameObject);
    }

    public void Reset() => backgroundGenerator.Reset();
}