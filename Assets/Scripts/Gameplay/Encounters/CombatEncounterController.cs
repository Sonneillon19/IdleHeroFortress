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
        }

        private void OnEncounterPrepared(EncounterPreparedEvent eventData)
        {
            activeEncounter = eventData.Encounter;
            resolvedEnemies = 0;
            resolving = false;

            if (waveManager != null)
                waveManager.ConfigureEncounterEnemyCount(activeEncounter.PlannedEnemies.Count);
        }

        private void OnEncounterResolved(EncounterResolvedEvent eventData)
        {
            if (activeEncounter == null || eventData.Encounter != activeEncounter)
                return;

            resolving = true;
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            ResolveEnemy("defeated");
        }

        private void OnEnemyReachedBase(EnemyReachedBaseEvent eventData)
        {
            if (countEnemiesReachingBase)
                ResolveEnemy("reached base");
        }

        private void ResolveEnemy(string reason)
        {
            EncounterRuntime encounter = EncounterDirector.Instance?.CurrentEncounter;

            if (encounter == null || encounter.State != EncounterState.Running || resolving)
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
                    $"[CombatEncounterController] Encounter victory with {resolvedEnemies} defeated enemies.",
                    this);
            }

            waveManager?.AdvanceAfterEncounterVictory();
        }
    }
}
