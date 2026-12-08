using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject[] enemies;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float spawnInterval = 2f;
    private float nextSpawn;
    public int TotalSpawned { get; private set; }
    private void Update()
    {
        if (!GameManager.IsPlaying || GameManager.Instance == null || !GameManager.Instance.CanSpawnEnemy) return;
        nextSpawn -= Time.deltaTime;
        if (nextSpawn > 0) return;
        SpawnNextEnemy();
        nextSpawn = Mathf.Max(.1f, spawnInterval);
    }

    public void ResetSpawnClock() { nextSpawn = 0; }

    public Enemy SpawnNextEnemy()
    {
        GameManager manager = GameManager.Instance;
        if (!GameManager.IsPlaying || manager == null || !manager.CanSpawnEnemy) return null;
        if (enemies == null || enemies.Length == 0 || spawnPoints == null || spawnPoints.Length == 0) return null;
        GameObject prefab = enemies[Random.Range(0, enemies.Length)];
        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
        if (prefab == null || point == null) return null;
        GameObject instance = Instantiate(prefab, point.position, Quaternion.identity);
        Enemy enemy = instance.GetComponent<Enemy>();
        if (enemy == null) { Destroy(instance); return null; }
        TotalSpawned++;
        manager.RegisterSpawnedEnemy(enemy);
        return enemy;
    }
}
