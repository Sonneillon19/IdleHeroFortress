using System.Collections;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Combat;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [Header("Spawn")]
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private bool autoSpawnOnStart = true;
        [SerializeField] private WaveManager waveManager;

        [Header("Respawn")]
        [SerializeField] private float respawnDelay = 2f;

        private GameObject currentEnemy;
        private Coroutine spawnCoroutine;

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void Start()
        {
            if (autoSpawnOnStart)
            {
                SpawnEnemy();
            }
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            if (eventData.EnemyObject != currentEnemy)
                return;

            if (spawnCoroutine != null)
                return;

            spawnCoroutine = StartCoroutine(SpawnAfterDelay());
        }

        private IEnumerator SpawnAfterDelay()
        {
            yield return new WaitForSeconds(respawnDelay);

            SpawnEnemy();

            spawnCoroutine = null;
        }

        public void SpawnEnemy()
        {
            if (enemyPrefab == null || spawnPoint == null)
                return;

            if (currentEnemy != null)
            {
                Destroy(currentEnemy);
            }

            currentEnemy = Instantiate(
                enemyPrefab,
                spawnPoint.position,
                Quaternion.identity
            );

            EnemyScalingComponent scaling = currentEnemy.GetComponent<EnemyScalingComponent>();

            if (scaling != null && waveManager != null)
            {
                scaling.ApplyWaveScaling(waveManager.CurrentWave);
            }
        }
    }
}