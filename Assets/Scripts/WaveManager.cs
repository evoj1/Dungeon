using System.Collections.Generic;
using UnityEngine;
using Unity.VisualScripting;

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
    [Header("Противники и ворота")]
    [SerializeField] private EnemyHealth skeletonPrefab;
    [SerializeField] private EnemyHealth hunterPrefab;
    [SerializeField] private EnemyHealth golemPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private WaveConfig[] waves;

    [Header("Появление групп")]
    [SerializeField, Min(1)] private int groupSize;
    [SerializeField, Min(0)] private float firstSpawnDelay;
    [SerializeField, Min(0.1f)] private float spawnInterval;
    [SerializeField, Min(0)] private float waveBreakDuration;
    [SerializeField, Min(0)] private float attackCooldown = 1f;
    private Transform keeper;

    [Header("Текущее состояние")]
    [SerializeField] private int currentWaveIndex;
    [SerializeField] private int spawnedCount;
    [SerializeField] private float spawnTimer;
    [SerializeField] private float breakTimer;
    [SerializeField] private bool isBetweenWaves;
    [SerializeField] private bool isGameOver;
    [SerializeField] private List<EnemyHealth> aliveElements = new List<EnemyHealth>();

    public int WaveNumber => currentWaveIndex + 1;
    public int WaveCount => waves.Length;
    public int SpawnedCount => spawnedCount;
    public float BreakTimer => breakTimer;
    public bool Completed { get; private set; }
    public IReadOnlyList<EnemyHealth> Enemies => aliveElements;

    // Запуск по кнопке и повторная игра используют один и тот же путь.
    public void BeginRun(Transform player)
    {
        keeper = player;
        foreach (EnemyHealth enemy in aliveElements)
        {
            if (!enemy) continue;
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }
        aliveElements.Clear();
        currentWaveIndex = 0;
        isGameOver = false;
        Completed = false;
        StartWave();
        enabled = true;
    }

    public void EndRun()
    {
        isGameOver = true;
        enabled = false;
    }

    private void StartWave()
    {
        spawnedCount = 0;
        spawnTimer = firstSpawnDelay;
        breakTimer = 0f;
        isBetweenWaves = false;
    }

    private void Update()
    {
        if (isGameOver || Time.timeScale == 0f) return;

        if (isBetweenWaves)
        {
            breakTimer -= Time.deltaTime;
            if (breakTimer <= 0f)
            {
                currentWaveIndex++;
                StartWave();
            }
            return;
        }

        RemoveDeadEnemies();
        WaveConfig currentWave = waves[currentWaveIndex];
        if (spawnedCount < currentWave.TotalCount)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                int before = spawnedCount;
                SpawnGroup();
                spawnTimer = spawnedCount == before ? .25f : spawnInterval;
            }
            return;
        }

        // Волна завершена, только когда вышла последняя группа и все враги погибли.
        if (aliveElements.Count > 0) return;
        if (WaveNumber == WaveCount)
        {
            Completed = true;
            EndRun();
        }
        else
        {
            isBetweenWaves = true;
            breakTimer = waveBreakDuration;
        }
    }

    private void RemoveDeadEnemies()
    {
        for (int i = aliveElements.Count - 1; i >= 0; i--)
        {
            EnemyHealth enemy = aliveElements[i];
            if (enemy && enemy.gameObject.activeSelf) continue;
            aliveElements.RemoveAt(i);
            if (enemy) Destroy(enemy.gameObject);
        }
    }

    // Пропускаем ворота, у которых стоит игрок или уже появился другой враг.
    private Transform FindFreeGate()
    {
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            Transform gate = spawnPoints[(spawnedCount + i) % spawnPoints.Length];
            if (Vector2.Distance(keeper.position, gate.position) < 2f) continue;
            bool occupied = false;
            foreach (EnemyHealth enemy in aliveElements)
            {
                if (Vector2.Distance(enemy.transform.position, gate.position) >= 1.5f) continue;
                occupied = true;
                break;
            }
            if (!occupied) return gate;
        }
        return null;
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
                prefab = skeletonPrefab;
            else if (spawnedCount < currentWave.skeletonCount + currentWave.hunterCount)
                prefab = hunterPrefab;
            else
                prefab = golemPrefab;

            Transform spawnPoint = FindFreeGate();
            if (!spawnPoint) return;

            EnemyHealth enemy = Instantiate(prefab, spawnPoint.position, Quaternion.identity);
            enemy.GetComponent<Variables>().declarations.Set("AttackCooldown", attackCooldown);
            aliveElements.Add(enemy);
            spawnedCount++;
        }
    }
}
