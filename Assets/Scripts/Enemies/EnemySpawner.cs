using System.Collections;
using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Gameplay.Encounters;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [Header("Legacy Fallback")]
        [SerializeField] private EnemyDefinition[] enemyDefinitions;

        [Header("Spawn")]
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform baseTarget;
        [SerializeField] private float spawnDelay = 0.5f;
        [SerializeField] private bool clearPreviousEncounterEnemies = true;

        private readonly List<GameObject> activeEnemies = new();
        private Coroutine spawnCoroutine;
        private EncounterRuntime activeEncounter;
        private int nextEnemyIndex;

        private void OnEnable()
        {
            EventBus.Subscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);

            if (spawnCoroutine != null)
                StopCoroutine(spawnCoroutine);
        }

        private void OnEncounterPrepared(EncounterPreparedEvent eventData)
        {
            activeEncounter = eventData.Encounter;
            nextEnemyIndex = 0;

            if (spawnCoroutine != null)
                StopCoroutine(spawnCoroutine);

            if (clearPreviousEncounterEnemies)
                ClearActiveEnemies();

            spawnCoroutine = StartCoroutine(SpawnEncounterRoutine());
        }

        private IEnumerator SpawnEncounterRoutine()
        {
            if (activeEncounter == null)
                yield break;

            IReadOnlyList<EnemyDefinition> planned = activeEncounter.PlannedEnemies;

            while (nextEnemyIndex < planned.Count)
            {
                SpawnEnemy(planned[nextEnemyIndex], activeEncounter.Context);
                nextEnemyIndex++;
                yield return new WaitForSeconds(spawnDelay);
            }

            spawnCoroutine = null;
        }

        private void SpawnEnemy(EnemyDefinition definition, EncounterContext context)
        {
            if (definition == null || definition.Prefab == null)
            {
                Debug.LogWarning("[EnemySpawner] Encounter contains an invalid enemy definition.", this);
                return;
            }

            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning("[EnemySpawner] No spawn points assigned.", this);
                return;
            }

            int spawnIndex = Mathf.Abs(context.DeterministicSeed + nextEnemyIndex) % spawnPoints.Length;
            Transform spawnPoint = spawnPoints[spawnIndex];

            GameObject enemy = Instantiate(
                definition.Prefab,
                spawnPoint.position,
                Quaternion.identity
            );

            EnemyDefinitionApplier applier = enemy.GetComponent<EnemyDefinitionApplier>();
            applier?.Apply(definition);

            EnemyMovementComponent movement = enemy.GetComponent<EnemyMovementComponent>();
            movement?.SetBaseTarget(baseTarget);

            EnemyScalingComponent scaling = enemy.GetComponent<EnemyScalingComponent>();
            scaling?.ApplyEncounterScaling(definition, context);

            activeEnemies.Add(enemy);

            Debug.Log(
                $"[EnemySpawner] Spawned '{definition.EnemyId}' " +
                $"{nextEnemyIndex + 1}/{activeEncounter.PlannedEnemies.Count} " +
                $"for {activeEncounter.RuntimeId}.",
                this);
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            RemoveActiveEnemy(eventData.EnemyObject);
        }

        private void OnEnemyReachedBase(EnemyReachedBaseEvent eventData)
        {
            RemoveActiveEnemy(eventData.EnemyObject);
        }

        private void RemoveActiveEnemy(GameObject enemy)
        {
            if (enemy != null)
                activeEnemies.Remove(enemy);

            activeEnemies.RemoveAll(item => item == null);
        }

        private void ClearActiveEnemies()
        {
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                if (activeEnemies[i] != null)
                    Destroy(activeEnemies[i]);
            }

            activeEnemies.Clear();
        }
    }
}
