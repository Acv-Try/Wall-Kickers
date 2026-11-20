using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Creates the player object and replaces it after a death. Each new player gets its
/// services from the spawn initializer, so the player never looks anything up itself.
/// </summary>
public class PlayerSpawner : MonoBehaviour, IPlayerSpawner
{
    [FormerlySerializedAs("Player")]
    [SerializeField] private GameObject playerPrefab;

    private ISpawnInitializer spawnInitializer;
    private IPlayerRegistry registry;
    private Vector3 spawnPosition;
    private GameObject player;

    public void Construct(ISpawnInitializer spawnInitializer, IPlayerRegistry registry)
    {
        this.spawnInitializer = spawnInitializer;
        this.registry = registry;
    }

    public void SpawnAt(Vector3 position)
    {
        spawnPosition = position;
        Respawn();
    }

    public void Respawn()
    {
        if (player != null) Destroy(player);

        player = Instantiate(playerPrefab, spawnPosition, Quaternion.identity);
        spawnInitializer?.Initialize(player);
        registry?.SetCurrent(player.transform);
    }
}
