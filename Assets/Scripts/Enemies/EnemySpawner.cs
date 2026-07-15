using System.Collections;
using System.Collections.Generic;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Gameplay.Deployment;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [Header("Legacy Fallback")]
        [SerializeField] private EnemyDefinition[] enemyDefinitions;

        [Header("Spawn")]
        [SerializeField] private EnemyDeploymentLayout deploymentLayout;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform baseTarget;
        [SerializeField] private float spawnDelay = 0.5f;
        [SerializeField] private bool clearPreviousEncounterEnemies = true;

        [Header("Expedition Enemy Behavior")]
        [SerializeField] private bool keepEnemiesStationary = true;
        [SerializeField] private bool disableEnemyOffense = true;

        private readonly List<GameObject> activeEnemies = new();
        private Coroutine spawnCoroutine;
        private EncounterRuntime activeEncounter;
        private int nextEnemyIndex;

        private void OnEnable()
        {
            EventBus.Subscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Subscribe<EncounterResolvedEvent>(OnEncounterResolved);
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Unsubscribe<EncounterResolvedEvent>(OnEncounterResolved);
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

        private void OnEncounterResolved(EncounterResolvedEvent eventData)
        {
            if (activeEncounter == null || eventData.Encounter != activeEncounter)
                return;

            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }

            if (eventData.Result.Outcome != EncounterOutcome.Victory)
                ClearActiveEnemies();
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

            Vector3 spawnPosition;
            bool isBoss = context.EncounterType == EncounterType.BossCombat || definition.IsBoss;

            if (deploymentLayout != null)
            {
                spawnPosition = deploymentLayout.GetWorldPosition(
                    nextEnemyIndex,
                    activeEncounter.PlannedEnemies.Count,
                    isBoss);
            }
            else if (spawnPoints != null && spawnPoints.Length > 0)
            {
                int spawnIndex = Mathf.Abs(context.DeterministicSeed + nextEnemyIndex) % spawnPoints.Length;
                spawnPosition = spawnPoints[spawnIndex].position;
            }
            else
            {
                Debug.LogWarning("[EnemySpawner] No EnemyDeploymentLayout or legacy spawn points assigned.", this);
                return;
            }

            GameObject enemy = Instantiate(
                definition.Prefab,
                spawnPosition,
                Quaternion.identity
            );

            EnemyDefinitionApplier applier = enemy.GetComponent<EnemyDefinitionApplier>();
            applier?.Apply(definition);

            ConfigureExpeditionBehavior(enemy);

            EnemyScalingComponent scaling = enemy.GetComponent<EnemyScalingComponent>();
            scaling?.ApplyEncounterScaling(definition, context);

            activeEnemies.Add(enemy);
            EventBus.Publish(new EncounterEnemySpawnedEvent(activeEncounter, enemy));

            Debug.Log(
                $"[EnemySpawner] Spawned '{definition.EnemyId}' " +
                $"{nextEnemyIndex + 1}/{activeEncounter.PlannedEnemies.Count} " +
                $"for {activeEncounter.RuntimeId}.",
                this);
        }

        private void ConfigureExpeditionBehavior(GameObject enemy)
        {
            EnemyMovementComponent movement = enemy.GetComponent<EnemyMovementComponent>();

            if (movement != null)
            {
                if (keepEnemiesStationary)
                    movement.enabled = false;
                else
                    movement.SetBaseTarget(baseTarget);
            }

            if (!disableEnemyOffense)
                return;

            AutoTargetComponent autoTarget = enemy.GetComponent<AutoTargetComponent>();
            if (autoTarget != null)
                autoTarget.enabled = false;

            AutoAttackComponent autoAttack = enemy.GetComponent<AutoAttackComponent>();
            if (autoAttack != null)
                autoAttack.enabled = false;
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
