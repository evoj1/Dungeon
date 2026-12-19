using UnityEngine;
using System.Collections.Generic;

public class WaveManager : MonoBehaviour
{
    [SerializeField] private EnemyHealth skeletonPrefab;
    [SerializeField] private EnemyHealth hunterPrefab;
    [SerializeField] private EnemyHealth golemPrefab;

    [SerializeField] private Transform[] spawnPoints;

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
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
