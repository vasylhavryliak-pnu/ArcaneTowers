using UnityEngine;

public class TestEnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MatchManager matchManager;
    [SerializeField] private Transform unitsParent;
    [SerializeField] private Transform leftBridge;
    [SerializeField] private Transform rightBridge;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private GameObject[] enemyUnitPrefabs;

    [Header("Spawn Timing")]
    [SerializeField] private bool spawningEnabled = true;
    [SerializeField] private float firstSpawnDelay = 3f;
    [SerializeField] private float spawnInterval = 7f;

    private float timer;

    private void Start()
    {
        timer = firstSpawnDelay;
    }

    private void Update()
    {
        if (!spawningEnabled || matchManager == null || matchManager.IsMatchOver) return;
        if (spawnPoints == null || spawnPoints.Length == 0 || enemyUnitPrefabs == null || enemyUnitPrefabs.Length == 0) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = matchManager.IsDoubleMana ? spawnInterval * 0.65f : spawnInterval;

        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
        GameObject prefab = enemyUnitPrefabs[Random.Range(0, enemyUnitPrefabs.Length)];
        if (point == null || prefab == null) return;

        GameObject spawned = Instantiate(prefab, point.position, Quaternion.identity, unitsParent);
        Unit unit = spawned.GetComponent<Unit>();
        if (unit != null)
        {
            unit.Initialize(Team.Enemy, leftBridge, rightBridge);
        }
    }
}