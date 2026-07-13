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
        public int EnemiesRemainingThisWave => Mathf.Max(0, EnemiesRequiredThisWave - ProcessedEnemiesInWave);

        public TerritoryDefinition ActiveTerritory => TerritoryManager.Instance != null
            ? TerritoryManager.Instance.ActiveTerritory
            : null;

        public bool IsBossWave => ActiveTerritory != null && ActiveTerritory.IsBossWave(CurrentWave);

        private Coroutine initializationCoroutine;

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

        public void ConfigureEncounterEnemyCount(int plannedEnemyCount)
        {
            EnemiesRequiredThisWave = Mathf.Max(0, plannedEnemyCount);
            DefeatedEnemiesInWave = 0;
            PublishProgress();
        }

        public void ReportEncounterEnemyResolved(string reason)
        {
            if (ProcessedEnemiesInWave >= EnemiesRequiredThisWave)
                return;

            DefeatedEnemiesInWave++;
            PublishProgress();

            Debug.Log(
                $"[WaveManager] Encounter enemy {reason}. Remaining: " +
                $"{EnemiesRemainingThisWave}/{EnemiesRequiredThisWave}",
                this);
        }

        public void AdvanceAfterEncounterVictory()
        {
            if (EnemiesRequiredThisWave > 0 && EnemiesRemainingThisWave > 0)
            {
                Debug.LogWarning(
                    "[WaveManager] Cannot advance while encounter enemies remain.",
                    this);
                return;
            }

            StartWave(CurrentWave + 1);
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

            string territoryId = ActiveTerritory != null ? ActiveTerritory.TerritoryId : "legacy";

            Debug.Log(
                $"[WaveManager] Territory '{territoryId}' wave {CurrentWave} started. " +
                $"Expected enemies: {EnemiesRequiredThisWave}. Boss wave: {IsBossWave}.",
                this);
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

        private int CalculateEnemiesForWave(int waveNumber)
        {
            TerritoryDefinition territory = ActiveTerritory;

            if (territory != null)
                return territory.IsBossWave(waveNumber) ? 1 : territory.CalculateEnemiesForWave(waveNumber);

            int safeInterval = Mathf.Max(1, enemiesIncreaseEveryWaves);
            int extraEnemies = (waveNumber - 1) / safeInterval;
            return Mathf.Min(baseEnemiesPerWave + extraEnemies, maxEnemiesPerWave);
        }

        private void LoadLegacyWaveProgress()
        {
            if (!saveWaveProgress || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            SaveData saveData = SaveManager.Instance.CurrentSave;
            saveData.EnsureDefaults();

            if (saveData.CombatProgress == null)
                return;

            CurrentWave = Mathf.Max(1, saveData.CombatProgress.CurrentWave);
            BestWaveReached = Mathf.Max(CurrentWave, saveData.CombatProgress.BestWaveReached);
        }

        private void SaveWaveProgressIfNeeded(bool writeToDisk)
        {
            if (!saveWaveProgress)
                return;

            TerritoryManager territoryManager = TerritoryManager.Instance;

            if (territoryManager != null && territoryManager.IsReady)
            {
                territoryManager.SetActiveWaveProgress(CurrentWave, BestWaveReached, writeToDisk);
                return;
            }

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            SaveData saveData = SaveManager.Instance.CurrentSave;
            saveData.EnsureDefaults();
            saveData.CombatProgress ??= new CombatProgressData();
            saveData.CombatProgress.SetCurrentWave(CurrentWave);
            saveData.CurrentStage = CurrentWave;

            if (writeToDisk)
                SaveManager.Instance.Save();
        }

        private void OnApplicationQuit()
        {
            SaveWaveProgressIfNeeded(true);
        }
    }
}
