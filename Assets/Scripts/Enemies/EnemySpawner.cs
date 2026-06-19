using System.Collections;
using System.Collections.Generic;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [Header("Spawn")]
        [SerializeField] private EnemyDefinition[] enemyDefinitions;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private bool autoSpawnOnStart = true;
        [SerializeField] private Transform baseTarget;

        [Header("Spawn Settings")]
        [SerializeField] private float spawnDelay = 0.5f;

        private readonly List<GameObject> activeEnemies = new();
        private int spawnedEnemiesThisWave;
        private Coroutine spawnCoroutine;

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void Start()
        {
            if (autoSpawnOnStart && waveManager != null)
            {
                StartSpawningWave();
            }
        }

        private void OnWaveStarted(WaveStartedEvent eventData)
        {
            StartSpawningWave();
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            if (eventData.EnemyObject != null)
            {
                activeEnemies.Remove(eventData.EnemyObject);
            }
        }

        private void StartSpawningWave()
        {
            spawnedEnemiesThisWave = 0;
            activeEnemies.Clear();

            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
            }

            spawnCoroutine = StartCoroutine(SpawnWaveRoutine());
        }

        private IEnumerator SpawnWaveRoutine()
        {
            while (CanSpawnMoreEnemiesThisWave())
            {
                CleanInactiveEnemies();
                SpawnEnemy();

                yield return new WaitForSeconds(spawnDelay);
            }

            spawnCoroutine = null;
        }

        private bool CanSpawnMoreEnemiesThisWave()
        {
            if (waveManager == null)
                return false;

            return spawnedEnemiesThisWave < waveManager.EnemiesRequiredThisWave;
        }

        private void SpawnEnemy()
        {
            if (enemyDefinitions == null || enemyDefinitions.Length == 0 || spawnPoints == null || spawnPoints.Length == 0 || waveManager == null)
            {
                Debug.LogWarning("[EnemySpawner] Missing enemyDefinitions, spawnPoints or waveManager.");
                return;
}
            EnemyDefinition selectedDefinition = GetRandomEnemyDefinition();

            if (selectedDefinition == null || selectedDefinition.Prefab == null)
            {
                Debug.LogWarning("[EnemySpawner] No valid enemy definition found.");
                return;
            }

            Transform selectedSpawnPoint = spawnPoints[
                Random.Range(0, spawnPoints.Length)
            ];

            GameObject enemy = Instantiate(
                selectedDefinition.Prefab,
                selectedSpawnPoint.position,
                Quaternion.identity
            );

            EnemyDefinitionApplier applier = enemy.GetComponent<EnemyDefinitionApplier>();

            if (applier != null)
            {
                applier.Apply(selectedDefinition);
            }

            EnemyMovementComponent movement = enemy.GetComponent<EnemyMovementComponent>();

            if (movement != null)
            {
                movement.SetBaseTarget(baseTarget);
            }
            
            spawnedEnemiesThisWave++;
            activeEnemies.Add(enemy);

            EnemyScalingComponent scaling = enemy.GetComponent<EnemyScalingComponent>();

            if (scaling != null)
            {
                scaling.ApplyWaveScaling(waveManager.CurrentWave);
            }

            Debug.Log(
                $"[EnemySpawner] Spawned enemy {spawnedEnemiesThisWave}/{waveManager.EnemiesRequiredThisWave}"
            );
        }

        private void CleanInactiveEnemies()
        {
            activeEnemies.RemoveAll(enemy => enemy == null);
        }

        private EnemyDefinition GetRandomEnemyDefinition()
        {
            if (enemyDefinitions == null || enemyDefinitions.Length == 0 || waveManager == null)
                return null;

            List<EnemyDefinition> validDefinitions = new();

            foreach (EnemyDefinition definition in enemyDefinitions)
            {
                if (definition == null)
                    continue;

                if (definition.IsBoss)
                    continue;

                if (waveManager.CurrentWave < definition.MinWave)
                    continue;

                validDefinitions.Add(definition);
            }

            if (validDefinitions.Count == 0)
                return null;

            int randomIndex = Random.Range(0, validDefinitions.Count);
            return validDefinitions[randomIndex];
        }
    }
}