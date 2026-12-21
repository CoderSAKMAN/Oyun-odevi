using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public class EnemyController : MonoBehaviour
{
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private List<GameObject> points = new List<GameObject>();
    [SerializeField, Min(0)] private int enemyCount = 5;
    [SerializeField] private float spawnSampleDistance = 2f;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private PlayerController playerController;

    private readonly HashSet<Enemy> activeEnemies = new HashSet<Enemy>();
    private int score;
    private float nextSpawnRetryTime;

    private void Start()
    {
        score = 0;
        UpdateScoreText();

        if (enemyPrefab == null || points == null || points.Count == 0)
        {
            Debug.LogWarning("Enemy prefab ve spawn/destination noktalarý atanmalýdýr.", this);
            return;
        }

        if (activeEnemies.Count < enemyCount)
            nextSpawnRetryTime = Time.time + 1f;
    }

    private void Update()
    {
        activeEnemies.RemoveWhere(enemy => enemy == null);

        if (enemyPrefab == null ||
            points == null ||
            points.Count == 0 ||
            activeEnemies.Count >= enemyCount ||
            Time.time < nextSpawnRetryTime)
        {
            return;
        }

        if (!SpawnEnemy())
            nextSpawnRetryTime = Time.time + 1f;
    }

    private bool SpawnEnemy()
    {
        if (enemyPrefab == null || points == null || points.Count == 0)
            return false;

        NavMeshAgent prefabAgent = enemyPrefab.GetComponent<NavMeshAgent>();
        int areaMask = prefabAgent != null ? prefabAgent.areaMask : NavMesh.AllAreas;
        int randomStartIndex = Random.Range(0, points.Count);

        for (int i = 0; i < points.Count; i++)
        {
            int pointIndex = (randomStartIndex + i) % points.Count;
            GameObject spawnPoint = points[pointIndex];

            if (spawnPoint == null)
                continue;

            if (!NavMesh.SamplePosition(
                    spawnPoint.transform.position,
                    out NavMeshHit hit,
                    spawnSampleDistance,
                    areaMask))
            {
                continue;
            }

            Enemy enemy = Instantiate(
                enemyPrefab,
                hit.position,
                spawnPoint.transform.rotation);

            activeEnemies.Add(enemy);
            enemy.Initialize(this, pointIndex, playerController);
            enemy.ApplyScoreBonus(score);
            return true;
        }

        Debug.LogWarning("Spawn noktalarýnýn yakýnýnda kullanýlabilir NavMesh bulunamadý.", this);
        return false;
    }

    internal void RegisterEnemyDeath(Enemy enemy)
    {
        if (enemy == null || !activeEnemies.Remove(enemy))
            return;

        score++;
        UpdateScoreText();

        if (playerController != null)
            playerController.SetScore(score);

        foreach (Enemy activeEnemy in activeEnemies)
        {
            if (activeEnemy != null)
                activeEnemy.ApplyScoreBonus(score);
        }
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
            scoreText.text = "Score: " + score.ToString();
    }

    internal bool AssignNextDestination(Enemy enemy, ref int destinationIndex)
    {
        if (enemy == null || points == null || points.Count == 0)
            return false;

        for (int i = 0; i < points.Count; i++)
        {
            destinationIndex = (destinationIndex + points.Count) % points.Count;

            GameObject destination = points[destinationIndex];
            destinationIndex++;

            if (destination == null)
                continue;

            if (enemy.TrySetDestination(destination.transform))
                return true;
        }

        return false;
    }
}
