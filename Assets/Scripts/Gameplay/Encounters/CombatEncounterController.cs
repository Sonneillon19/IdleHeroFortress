using System.Collections.Generic;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Encounters
{
    public sealed class CombatEncounterController : MonoBehaviour
    {
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private bool countEnemiesReachingBase;
        [SerializeField] private bool logResolution;

        private readonly HashSet<GameObject> spawnedEnemies = new();

        private int resolvedEnemies;
        private bool resolving;
        private EncounterRuntime activeEncounter;

        private void Awake()
        {
            if (waveManager == null)
                waveManager = FindFirstObjectByType<WaveManager>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Subscribe<EncounterEnemySpawnedEvent>(OnEncounterEnemySpawned);
            EventBus.Subscribe<EncounterResolvedEvent>(OnEncounterResolved);
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Unsubscribe<EncounterEnemySpawnedEvent>(OnEncounterEnemySpawned);
            EventBus.Unsubscribe<EncounterResolvedEvent>(OnEncounterResolved);
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);

            spawnedEnemies.Clear();
        }

        private void OnEncounterPrepared(EncounterPreparedEvent eventData)
        {
            activeEncounter = eventData.Encounter;
            resolvedEnemies = 0;
            resolving = false;
            spawnedEnemies.Clear();

            if (waveManager != null && activeEncounter != null)
                waveManager.ConfigureEncounterEnemyCount(activeEncounter.PlannedEnemies.Count);
        }

        private void OnEncounterEnemySpawned(EncounterEnemySpawnedEvent eventData)
        {
            if (activeEncounter == null ||
                eventData.Encounter != activeEncounter ||
                eventData.EnemyObject == null)
            {
                return;
            }

            spawnedEnemies.Add(eventData.EnemyObject);
        }

        private void OnEncounterResolved(EncounterResolvedEvent eventData)
        {
            if (activeEncounter == null || eventData.Encounter != activeEncounter)
                return;

            resolving = true;
            spawnedEnemies.Clear();
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            ResolveEnemy(eventData.EnemyObject, "defeated");
        }

        private void OnEnemyReachedBase(EnemyReachedBaseEvent eventData)
        {
            if (countEnemiesReachingBase)
                ResolveEnemy(eventData.EnemyObject, "reached base");
        }

        private void ResolveEnemy(GameObject enemyObject, string reason)
        {
            EncounterRuntime encounter = EncounterDirector.Instance?.CurrentEncounter;

            if (encounter == null ||
                encounter != activeEncounter ||
                encounter.State != EncounterState.Running ||
                resolving ||
                enemyObject == null)
            {
                return;
            }

            // Ignore delayed death/reached-base events from an older encounter.
            if (!spawnedEnemies.Remove(enemyObject))
                return;

            int required = encounter.PlannedEnemies.Count;

            if (required <= 0 || resolvedEnemies >= required)
                return;

            resolvedEnemies++;
            waveManager?.ReportEncounterEnemyResolved(reason);

            if (resolvedEnemies < required)
                return;

            resolving = true;

            EncounterDirector.Instance.CompleteCurrentEncounter(
                resolvedEnemies,
                "All planned enemies were defeated."
            );

            if (logResolution)
            {
                Debug.Log(
                    $"[CombatEncounterController] Encounter victory with " +
                    $"{resolvedEnemies} defeated enemies.",
                    this);
            }

            waveManager?.AdvanceAfterEncounterVictory();
        }
    }
}
