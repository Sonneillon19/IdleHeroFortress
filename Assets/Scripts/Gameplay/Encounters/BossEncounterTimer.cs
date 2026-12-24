using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Combat;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Encounters
{
    public sealed class BossEncounterTimer : MonoBehaviour
    {
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private bool logTimeout;

        public float RemainingSeconds { get; private set; }
        public float DurationSeconds { get; private set; }
        public bool IsRunning { get; private set; }

        private EncounterRuntime trackedEncounter;

        private void Awake()
        {
            if (waveManager == null)
                waveManager = FindFirstObjectByType<WaveManager>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Subscribe<EncounterResolvedEvent>(OnEncounterResolved);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Unsubscribe<EncounterResolvedEvent>(OnEncounterResolved);
            StopTimer();
        }

        private void Update()
        {
            if (!IsRunning || trackedEncounter == null)
                return;

            if (trackedEncounter.State != EncounterState.Running)
                return;

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);
            PublishRunningTimer();

            if (RemainingSeconds > 0f)
                return;

            HandleTimeout();
        }

        private void OnEncounterPrepared(EncounterPreparedEvent eventData)
        {
            trackedEncounter = eventData.Encounter;

            if (trackedEncounter == null || !trackedEncounter.Context.IsBoss)
            {
                StopTimer();
                return;
            }

            TerritoryDefinition territory = TerritoryManager.Instance?.ActiveTerritory;
            float baseDuration = territory != null ? territory.BossTimeLimitSeconds : 30f;
            DurationSeconds = Mathf.Max(1f, baseDuration * trackedEncounter.Context.BossTimerMultiplier);
            RemainingSeconds = DurationSeconds;
            IsRunning = true;
            PublishRunningTimer();
        }

        private void PublishRunningTimer()
        {
            string bossName = trackedEncounter.PlannedEnemies.Count > 0 ? trackedEncounter.PlannedEnemies[0].DisplayName : null;
            EventBus.Publish(new BossTimerChangedEvent(RemainingSeconds, DurationSeconds, true, bossName));
        }

        private void OnEncounterResolved(EncounterResolvedEvent eventData)
        {
            if (trackedEncounter == null || eventData.Encounter != trackedEncounter)
                return;

            StopTimer();
        }

        private void HandleTimeout()
        {
            IsRunning = false;

            EncounterRuntime encounter = EncounterDirector.Instance?.CurrentEncounter;
            if (encounter == null || !encounter.Context.IsBoss)
                return;

            string bossName = encounter.PlannedEnemies.Count > 0 ? encounter.PlannedEnemies[0]?.DisplayName : null;
            EncounterDirector.Instance.EscapeCurrentEncounter(
                0,
                "Boss encounter time expired."
            );

            waveManager?.HandleBossEscape(encounter.Context.WaveNumber);
            EventBus.Publish(new BossEscapedEvent(
                encounter.Context.TerritoryId,
                encounter.Context.WaveNumber,
                encounter.Context.RetryCount,
                bossName
            ));

            if (logTimeout)
            {
                Debug.Log(
                    $"[BossEncounterTimer] Boss escaped at wave {encounter.Context.WaveNumber}.",
                    this);
            }
        }

        private void StopTimer()
        {
            IsRunning = false;
            RemainingSeconds = 0f;
            DurationSeconds = 0f;
            trackedEncounter = null;
            EventBus.Publish(new BossTimerChangedEvent(0f, 0f, false));
        }
    }
}
