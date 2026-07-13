using System.Collections;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    public sealed class WaveManager : MonoBehaviour
    {
        [Header("Legacy Wave Settings (fallback only)")]
        [SerializeField] private int enemiesPerWave = 5;
        [SerializeField] private int baseEnemiesPerWave = 3;
        [SerializeField] private int maxEnemiesPerWave = 50;
        [SerializeField] private int enemiesIncreaseEveryWaves = 2;

        [Header("Persistence")]
        [SerializeField] private bool saveWaveProgress = true;
        [SerializeField] private bool saveOnWaveStart = true;

        public int EnemiesRequiredThisWave { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public int BestWaveReached { get; private set; } = 1;

        public int DefeatedEnemiesInWave { get; private set; }
        public int ProcessedEnemiesInWave => DefeatedEnemiesInWave;
        public int EnemiesRemainingThisWave => Mathf.Max(
            0,
            EnemiesRequiredThisWave - ProcessedEnemiesInWave
        );

        public TerritoryDefinition ActiveTerritory => TerritoryManager.Instance != null
            ? TerritoryManager.Instance.ActiveTerritory
            : null;

        public bool IsBossWave => ActiveTerritory != null &&
                                  ActiveTerritory.IsBossWave(CurrentWave);

        private Coroutine initializationCoroutine;

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        private void Start()
        {
            initializationCoroutine = StartCoroutine(InitializeWaveRoutine());
        }

        private IEnumerator InitializeWaveRoutine()
        {
            if (TerritoryManager.Instance != null)
            {
                while (!TerritoryManager.Instance.IsReady)
                    yield return null;

                TerritoryProgressData progress = TerritoryManager.Instance.ActiveProgress;

                if (progress != null)
                {
                    CurrentWave = Mathf.Max(1, progress.CurrentWave);
                    BestWaveReached = Mathf.Max(1, progress.HighestWaveReached);
                }
            }
            else
            {
                LoadLegacyWaveProgress();
            }

            StartWave(CurrentWave);
            initializationCoroutine = null;
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            ResolveEnemy("defeated");
        }

        private void OnEnemyReachedBase(EnemyReachedBaseEvent eventData)
        {
            // Kept temporarily for compatibility with the current combat loop.
            // Sprint 23 removes base-reaching enemies from the primary territory mode.
            ResolveEnemy("reached base");
        }

        private void ResolveEnemy(string reason)
        {
            if (ProcessedEnemiesInWave >= EnemiesRequiredThisWave)
                return;

            DefeatedEnemiesInWave++;
            PublishProgress();

            Debug.Log(
                $"[WaveManager] Enemy {reason}. Remaining: " +
                $"{EnemiesRemainingThisWave}/{EnemiesRequiredThisWave}"
            );

            if (ProcessedEnemiesInWave >= EnemiesRequiredThisWave)
                AdvanceWave();
        }

        private void StartWave(int waveNumber)
        {
            CurrentWave = Mathf.Max(1, waveNumber);
            BestWaveReached = Mathf.Max(BestWaveReached, CurrentWave);
            EnemiesRequiredThisWave = CalculateEnemiesForWave(CurrentWave);
            DefeatedEnemiesInWave = 0;

            SaveWaveProgressIfNeeded(saveOnWaveStart);

            EventBus.Publish(new WaveStartedEvent(CurrentWave));
            PublishProgress();

            string territoryId = ActiveTerritory != null
                ? ActiveTerritory.TerritoryId
                : "legacy";

            Debug.Log(
                $"[WaveManager] Territory '{territoryId}' wave {CurrentWave} started. " +
                $"Enemies: {EnemiesRequiredThisWave}. Best wave: {BestWaveReached}. " +
                $"Boss wave: {IsBossWave}."
            );
        }

        private void PublishProgress()
        {
            EventBus.Publish(new WaveProgressChangedEvent(
                CurrentWave,
                ProcessedEnemiesInWave,
                EnemiesRequiredThisWave,
                EnemiesRemainingThisWave
            ));
        }

        private void AdvanceWave()
        {
            StartWave(CurrentWave + 1);
        }

        private int CalculateEnemiesForWave(int waveNumber)
        {
            TerritoryDefinition territory = ActiveTerritory;

            if (territory != null)
                return territory.CalculateEnemiesForWave(waveNumber);

            int safeInterval = Mathf.Max(1, enemiesIncreaseEveryWaves);
            int extraEnemies = (waveNumber - 1) / safeInterval;
            int totalEnemies = baseEnemiesPerWave + extraEnemies;
            return Mathf.Min(totalEnemies, maxEnemiesPerWave);
        }

        private void LoadLegacyWaveProgress()
        {
            if (!saveWaveProgress ||
                SaveManager.Instance == null ||
                SaveManager.Instance.CurrentSave == null)
            {
                return;
            }

            SaveData saveData = SaveManager.Instance.CurrentSave;
            saveData.EnsureDefaults();

            if (saveData.CombatProgress == null)
                return;

            CurrentWave = Mathf.Max(1, saveData.CombatProgress.CurrentWave);
            BestWaveReached = Mathf.Max(1, saveData.CombatProgress.BestWaveReached);

            if (CurrentWave > BestWaveReached)
                BestWaveReached = CurrentWave;
        }

        private void SaveWaveProgressIfNeeded(bool writeToDisk)
        {
            if (!saveWaveProgress)
                return;

            TerritoryManager territoryManager = TerritoryManager.Instance;

            if (territoryManager != null && territoryManager.IsReady)
            {
                territoryManager.SetActiveWaveProgress(
                    CurrentWave,
                    BestWaveReached,
                    writeToDisk
                );
                return;
            }

            SaveLegacyWaveProgress(writeToDisk);
        }

        private void SaveLegacyWaveProgress(bool writeToDisk)
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            SaveData saveData = SaveManager.Instance.CurrentSave;
            saveData.EnsureDefaults();
            saveData.CombatProgress ??= new CombatProgressData();
            saveData.CombatProgress.SetCurrentWave(CurrentWave);
            saveData.CurrentStage = CurrentWave;
            BestWaveReached = Mathf.Max(BestWaveReached, saveData.CombatProgress.BestWaveReached);

            if (writeToDisk)
                SaveManager.Instance.Save();
        }

        private void OnApplicationQuit()
        {
            SaveWaveProgressIfNeeded(true);
        }
    }
}
