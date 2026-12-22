using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class WaveConfig
{
    [Min(0)] public int skeletonCount;
    [Min(0)] public int hunterCount;
    [Min(0)] public int golemCount;
    public int TotalCount => skeletonCount + hunterCount + golemCount;
}

public class WaveManager : MonoBehaviour
{
    [SerializeField] private EnemyHealth skeletonPrefab;
    [SerializeField] private EnemyHealth hunterPrefab;
    [SerializeField] private EnemyHealth golemPrefab;

    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private WaveConfig[] waves;

    [SerializeField] private int groupSize;
    [SerializeField] private float firstSpawnDelay;
    [SerializeField] private float spawnInterval;
    [SerializeField] private float waveBreakDuration;

    [SerializeField] private int currentWaveIndex;
    [SerializeField] private int spawnedCount;
    [SerializeField] private float spawnTimer;
    [SerializeField] private float breakTimer;
    [SerializeField] private bool isBetweenWaves;
    [SerializeField] private bool isGameOver;

    [SerializeField] private List<EnemyHealth> aliveElements = new List<EnemyHealth>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentWaveIndex = 0;
        isGameOver = false;
        StartWave();
    }

    void StartWave()
    {
        spawnedCount = 0;
        spawnTimer = firstSpawnDelay;
        breakTimer = 0f;
        isBetweenWaves = false;

        Debug.Log($"Волна {currentWaveIndex + 1}. Всего врагов: {waves[currentWaveIndex].TotalCount}");
    }

    // Update is called once per frame
    void Update()
    {
        if (isGameOver || isBetweenWaves) return;

        WaveConfig currentWave = waves[currentWaveIndex];

        if (spawnedCount >= currentWave.TotalCount) return;

        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnGroup();
            spawnTimer = spawnInterval;
        }
    }
    private void SpawnGroup()
    {
        WaveConfig currentWave = waves[currentWaveIndex];

        int remaining = currentWave.TotalCount - spawnedCount;
        int count = Mathf.Min(groupSize, remaining);

        for (int i = 0; i < count; i++)
        {
            EnemyHealth prefab;

            if (spawnedCount < currentWave.skeletonCount)
            {
                prefab = skeletonPrefab;
            }
            else if (spawnedCount < currentWave.skeletonCount 
                    + currentWave.hunterCount)
            {
                prefab = hunterPrefab;
            }
            else
            {
                prefab = golemPrefab;
            }

            int pointIndex = spawnedCount % spawnPoints.Length;
            Transform spawnPoint = spawnPoints[pointIndex];

            EnemyHealth enemy = Instantiate(
                prefab,
                spawnPoint.position,
                Quaternion.identity
            );

            aliveElements.Add(enemy);
            spawnedCount++;
        }
    }
}
