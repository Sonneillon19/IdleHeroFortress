using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression.Territories;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Encounters
{
    public sealed class EncounterDirector : MonoBehaviour
    {
        public static EncounterDirector Instance { get; private set; }

        [Header("Behavior")]
        [SerializeField] private bool autoBeginPreparedEncounter = true;
        [SerializeField] private bool logStateChanges;

        public EncounterRuntime CurrentEncounter { get; private set; }
        public EncounterContext CurrentContext => CurrentEncounter?.Context;
        public bool HasActiveEncounter => CurrentEncounter != null &&
                                          CurrentEncounter.State != EncounterState.Completed &&
                                          CurrentEncounter.State != EncounterState.Failed &&
                                          CurrentEncounter.State != EncounterState.Cancelled;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Subscribe<TerritoryChangedEvent>(OnTerritoryChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Unsubscribe<TerritoryChangedEvent>(OnTerritoryChanged);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public EncounterRuntime PrepareEncounter(
            TerritoryDefinition territory,
            int waveNumber,
            int retryCount = 0,
            bool offlineSimulation = false)
        {
            if (territory == null)
            {
                Debug.LogWarning("[EncounterDirector] Cannot prepare an encounter without a territory.", this);
                return null;
            }

            if (HasActiveEncounter)
                CancelCurrentEncounter("A new encounter was prepared.");

            int safeWave = Mathf.Max(1, waveNumber);
            EncounterType encounterType = ResolveEncounterType(territory, safeWave);
            int seed = BuildDeterministicSeed(territory.TerritoryId, safeWave, retryCount);

            EncounterContext context = new(
                territory,
                safeWave,
                encounterType,
                seed,
                retryCount,
                offlineSimulation);

            CurrentEncounter = new EncounterRuntime(context);
            CurrentEncounter.SetPlannedEnemies(
                EncounterCompositionBuilder.Build(territory, context)
            );

            if (CurrentEncounter.PlannedEnemies.Count == 0 && context.IsCombat)
            {
                Debug.LogWarning(
                    $"[EncounterDirector] No valid enemies were planned for " +
                    $"'{territory.TerritoryId}' wave {safeWave} ({encounterType}).",
                    this);
            }

            ChangeState(EncounterState.Ready);

            EventBus.Publish(new EncounterPreparedEvent(CurrentEncounter));

            if (logStateChanges)
            {
                Debug.Log(
                    $"[EncounterDirector] Prepared {encounterType} for " +
                    $"'{territory.TerritoryId}' wave {safeWave}. Seed: {seed}.",
                    this);
            }

            if (autoBeginPreparedEncounter)
                BeginCurrentEncounter();

            return CurrentEncounter;
        }

        public bool BeginCurrentEncounter()
        {
            if (CurrentEncounter == null || CurrentEncounter.State != EncounterState.Ready)
                return false;

            return ChangeState(EncounterState.Running);
        }

        public bool BeginResolution()
        {
            if (CurrentEncounter == null || CurrentEncounter.State != EncounterState.Running)
                return false;

            return ChangeState(EncounterState.Resolving);
        }

        public EncounterResult CompleteCurrentEncounter(
            int defeatedEnemies,
            string reason = "")
        {
            return ResolveCurrentEncounter(
                EncounterState.Completed,
                EncounterOutcome.Victory,
                defeatedEnemies,
                reason);
        }

        public EncounterResult FailCurrentEncounter(
            int defeatedEnemies,
            string reason = "")
        {
            return ResolveCurrentEncounter(
                EncounterState.Failed,
                EncounterOutcome.Failure,
                defeatedEnemies,
                reason);
        }

        public EncounterResult EscapeCurrentEncounter(
            int defeatedEnemies,
            string reason = "Boss escaped")
        {
            return ResolveCurrentEncounter(
                EncounterState.Failed,
                EncounterOutcome.Escaped,
                defeatedEnemies,
                reason);
        }

        public bool CancelCurrentEncounter(string reason = "")
        {
            if (CurrentEncounter == null)
                return false;

            if (!ChangeState(EncounterState.Cancelled))
                return false;

            EncounterResult result = new(
                CurrentEncounter.RuntimeId,
                EncounterOutcome.Cancelled,
                0,
                CurrentEncounter.ElapsedRealtime,
                reason);

            EventBus.Publish(new EncounterResolvedEvent(CurrentEncounter, result));
            return true;
        }

        private void OnWaveStarted(WaveStartedEvent eventData)
        {
            TerritoryManager territoryManager = TerritoryManager.Instance;

            if (territoryManager == null || !territoryManager.IsReady)
            {
                Debug.LogWarning(
                    "[EncounterDirector] Wave started before TerritoryManager was ready.",
                    this);
                return;
            }

            int retryCount = 0;
            if (territoryManager.ActiveProgress != null &&
                territoryManager.ActiveTerritory != null &&
                territoryManager.ActiveTerritory.IsBossWave(eventData.WaveNumber))
            {
                retryCount = territoryManager.ActiveProgress.BossRetryCount;
            }

            PrepareEncounter(
                territoryManager.ActiveTerritory,
                eventData.WaveNumber,
                retryCount);
        }

        private void OnTerritoryChanged(TerritoryChangedEvent eventData)
        {
            if (HasActiveEncounter)
                CancelCurrentEncounter("Active territory changed.");
        }

        private EncounterResult ResolveCurrentEncounter(
            EncounterState finalState,
            EncounterOutcome outcome,
            int defeatedEnemies,
            string reason)
        {
            if (CurrentEncounter == null)
                return null;

            if (CurrentEncounter.State == EncounterState.Running && !BeginResolution())
                return null;

            if (CurrentEncounter.State != EncounterState.Resolving)
                return null;

            if (!ChangeState(finalState))
                return null;

            EncounterResult result = new(
                CurrentEncounter.RuntimeId,
                outcome,
                defeatedEnemies,
                CurrentEncounter.ElapsedRealtime,
                reason);

            EventBus.Publish(new EncounterResolvedEvent(CurrentEncounter, result));

            if (logStateChanges)
            {
                Debug.Log(
                    $"[EncounterDirector] Encounter '{CurrentEncounter.RuntimeId}' " +
                    $"resolved as {outcome}. Duration: {result.DurationSeconds:0.00}s.",
                    this);
            }

            return result;
        }

        private bool ChangeState(EncounterState nextState)
        {
            if (CurrentEncounter == null)
                return false;

            EncounterState previousState = CurrentEncounter.State;

            if (!CurrentEncounter.TrySetState(nextState))
            {
                Debug.LogWarning(
                    $"[EncounterDirector] Invalid encounter transition: " +
                    $"{previousState} -> {nextState}.",
                    this);
                return false;
            }

            EventBus.Publish(new EncounterStateChangedEvent(
                CurrentEncounter,
                previousState,
                nextState));

            return true;
        }

        private static EncounterType ResolveEncounterType(
            TerritoryDefinition territory,
            int waveNumber)
        {
            if (territory.IsBossWave(waveNumber))
                return EncounterType.BossCombat;

            // Elite selection will become data-driven when Combat Encounter
            // consumes TerritoryDefinition.EliteEnemies in the next sprint.
            return EncounterType.NormalCombat;
        }

        private static int BuildDeterministicSeed(
            string territoryId,
            int waveNumber,
            int retryCount)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + StableStringHash(territoryId);
                hash = hash * 31 + waveNumber;
                hash = hash * 31 + retryCount;
                return hash;
            }
        }

        private static int StableStringHash(string value)
        {
            unchecked
            {
                int hash = 23;

                if (string.IsNullOrEmpty(value))
                    return hash;

                for (int i = 0; i < value.Length; i++)
                    hash = hash * 31 + value[i];

                return hash;
            }
        }
    }
}
