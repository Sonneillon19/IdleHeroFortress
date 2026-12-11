using System.Collections;
using System.Collections.Generic;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Gameplay.Deployment;
using IdleHeroFortress.Gameplay.Expedition;
using IdleHeroFortress.Progression.Territories;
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
        private Coroutine synchronizationCoroutine;
        private EncounterRuntime activeEncounter;
        private int nextEnemyIndex;
        private bool developerSandboxActive;
        private Coroutine developerSandboxCoroutine;

        public bool IsDeveloperSandboxActive => developerSandboxActive;
        internal float SpawnDelay => Mathf.Max(0f, spawnDelay);
        internal EnemyDeploymentLayout DeploymentLayout => deploymentLayout;
        internal bool SupportsOfflineSimulation => keepEnemiesStationary && disableEnemyOffense && deploymentLayout != null;
        public int DeveloperSandboxEnemyCount
        {
            get
            {
                activeEnemies.RemoveAll(item => item == null);
                return developerSandboxActive ? activeEnemies.Count : 0;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Subscribe<EncounterPresentationReadyEvent>(OnEncounterPresentationReady);
            EventBus.Subscribe<EncounterResolvedEvent>(OnEncounterResolved);
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);

            synchronizationCoroutine = StartCoroutine(SynchronizeWithCurrentEncounter());
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Unsubscribe<EncounterPresentationReadyEvent>(OnEncounterPresentationReady);
            EventBus.Unsubscribe<EncounterResolvedEvent>(OnEncounterResolved);
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);

            if (synchronizationCoroutine != null)
            {
                StopCoroutine(synchronizationCoroutine);
                synchronizationCoroutine = null;
            }

            if (spawnCoroutine != null)
                StopCoroutine(spawnCoroutine);

            if (developerSandboxCoroutine != null)
            {
                StopCoroutine(developerSandboxCoroutine);
                developerSandboxCoroutine = null;
            }
        }


        private IEnumerator SynchronizeWithCurrentEncounter()
        {
            // The first EncounterPreparedEvent may be published before this object
            // subscribes during additive scene startup. Reconcile with the director
            // after one frame so the first encounter can never remain spawnless.
            yield return null;

            EncounterRuntime currentEncounter = EncounterDirector.Instance?.CurrentEncounter;
            if (currentEncounter != null && currentEncounter != activeEncounter)
                OnEncounterPrepared(new EncounterPreparedEvent(currentEncounter));

            synchronizationCoroutine = null;
        }

        private void OnEncounterPrepared(EncounterPreparedEvent eventData)
        {
            developerSandboxActive = false;
            if (developerSandboxCoroutine != null)
            {
                StopCoroutine(developerSandboxCoroutine);
                developerSandboxCoroutine = null;
            }
            activeEncounter = eventData.Encounter;
            nextEnemyIndex = 0;

            if (spawnCoroutine != null)
                StopCoroutine(spawnCoroutine);

            if (clearPreviousEncounterEnemies)
                ClearActiveEnemies();

            // Presentation is optional. Without a controller, preserve the previous
            // immediate-spawn behavior so test scenes and future modes do not break.
            if (!IdleHeroFortress.Gameplay.Presentation.ExpeditionPresentationController.IsAvailable)
            {
                BeginSpawning(activeEncounter);
                return;
            }

            // Use an explicit handshake instead of relying only on event ordering.
            // During additive scene loading the presentation controller may publish
            // its ready event before this spawner has reconciled the current runtime.
            var presentation = IdleHeroFortress.Gameplay.Presentation.ExpeditionPresentationController.Instance;

            if (presentation.IsReadyFor(activeEncounter))
                BeginSpawning(activeEncounter);
            else
                presentation.EnsurePresentation(activeEncounter);
        }

        private void OnEncounterPresentationReady(EncounterPresentationReadyEvent eventData)
        {
            if (eventData.Encounter == null || eventData.Encounter != activeEncounter)
                return;

            BeginSpawning(eventData.Encounter);
        }

        public bool StartDeveloperSandbox(
            EnemyDefinition definition,
            TerritoryDefinition territory,
            EncounterType encounterType,
            int waveNumber,
            int quantity)
        {
            if (definition == null || definition.Prefab == null || territory == null)
                return false;

            if (developerSandboxCoroutine != null)
            {
                StopCoroutine(developerSandboxCoroutine);
                developerSandboxCoroutine = null;
            }

            EncounterDirector.Instance?.CancelCurrentEncounter("Developer enemy sandbox started.");

            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }

            ClearActiveEnemies();
            activeEncounter = null;
            nextEnemyIndex = 0;
            developerSandboxActive = true;

            EncounterContext context = new(
                territory,
                Mathf.Max(1, waveNumber),
                encounterType,
                Random.Range(int.MinValue, int.MaxValue));

            developerSandboxCoroutine = StartCoroutine(
                SpawnDeveloperSandboxRoutine(definition, context, Mathf.Clamp(quantity, 1, 50)));
            return true;
        }

        public void ClearDeveloperSandbox()
        {
            if (developerSandboxCoroutine != null)
            {
                StopCoroutine(developerSandboxCoroutine);
                developerSandboxCoroutine = null;
            }

            developerSandboxActive = false;
            ClearActiveEnemies();
        }

        private IEnumerator SpawnDeveloperSandboxRoutine(
            EnemyDefinition definition,
            EncounterContext context,
            int quantity)
        {
            for (int index = 0; index < quantity; index++)
            {
                if (!developerSandboxActive)
                    yield break;

                SpawnDeveloperEnemy(definition, context, index, quantity);
                yield return new WaitForSeconds(spawnDelay);
            }

            developerSandboxCoroutine = null;
        }

        private void SpawnDeveloperEnemy(
            EnemyDefinition definition,
            EncounterContext context,
            int index,
            int total)
        {
            bool isBoss = context.IsBoss || definition.IsBoss;
            Vector3 spawnPosition;

            if (deploymentLayout != null)
            {
                spawnPosition = deploymentLayout.GetWorldPosition(index, total, isBoss);
            }
            else if (spawnPoints != null && spawnPoints.Length > 0)
            {
                spawnPosition = spawnPoints[index % spawnPoints.Length].position;
            }
            else
            {
                Debug.LogWarning("[EnemySpawner] No deployment layout or spawn points for developer sandbox.", this);
                return;
            }

            GameObject enemy = Instantiate(definition.Prefab, spawnPosition, Quaternion.identity);
            enemy.AddComponent<DeveloperSpawnedEnemyMarker>();
            enemy.GetComponent<EnemyDefinitionApplier>()?.Apply(definition);
            ConfigureExpeditionBehavior(enemy);
            enemy.GetComponent<EnemyScalingComponent>()?.ApplyEncounterScaling(definition, context);
            activeEnemies.Add(enemy);
        }

        private void BeginSpawning(EncounterRuntime encounter)
        {
            if (encounter == null || encounter != activeEncounter)
                return;

            if (spawnCoroutine != null)
                StopCoroutine(spawnCoroutine);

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
