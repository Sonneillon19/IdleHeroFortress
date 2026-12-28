using System.Collections;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Offline;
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

        [Header("Expedition Loop")]
        [SerializeField] private bool logExpeditionState;

        public int EnemiesRequiredThisWave { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public int BestWaveReached { get; private set; } = 1;
        public int DefeatedEnemiesInWave { get; private set; }
        public int ProcessedEnemiesInWave => DefeatedEnemiesInWave;
        public int EnemiesRemainingThisWave => Mathf.Max(0, EnemiesRequiredThisWave - ProcessedEnemiesInWave);

        public TerritoryDefinition ActiveTerritory => TerritoryManager.Instance != null
            ? TerritoryManager.Instance.ActiveTerritory
            : null;

        public TerritoryProgressData ActiveProgress => TerritoryManager.Instance?.ActiveProgress;
        public bool IsBossWave => ActiveTerritory != null && ActiveTerritory.IsBossWave(CurrentWave);
        public bool IsFarming => ActiveProgress != null && ActiveProgress.IsFarming && !IsBossWave;

        private Coroutine initializationCoroutine;

        private void Start()
        {
            initializationCoroutine = StartCoroutine(InitializeWaveRoutine());
        }

        private void Update()
        {
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null && ActiveProgress != null && initializationCoroutine == null)
                save.Balance.Current.Seconds += Time.deltaTime;
        }

        private IEnumerator InitializeWaveRoutine()
        {
            if (TerritoryManager.Instance != null)
            {
                while (!TerritoryManager.Instance.IsReady)
                    yield return null;

                OfflineProgressSystem.Instance?.ProcessStartupOfflineProgress();
                TerritoryProgressData progress = TerritoryManager.Instance.ActiveProgress;

                if (progress != null)
                {
                    progress.EnsureDefaults();
                    ReconcileExpeditionState(progress, TerritoryManager.Instance.ActiveTerritory);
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

        /// <summary>
        /// Rebuilds the scene-local wave runtime from the active territory progress.
        /// The current encounter must be cancelled before calling this method.
        /// </summary>
        public bool RestartFromActiveTerritory()
        {
            TerritoryManager territoryManager = TerritoryManager.Instance;
            TerritoryProgressData progress = territoryManager != null
                ? territoryManager.ActiveProgress
                : null;

            if (territoryManager == null || !territoryManager.IsReady || progress == null)
            {
                Debug.LogWarning(
                    "[WaveManager] Cannot restart because the active territory runtime is unavailable.",
                    this);
                return false;
            }

            if (initializationCoroutine != null)
            {
                StopCoroutine(initializationCoroutine);
                initializationCoroutine = null;
            }

            progress.EnsureDefaults();
            ReconcileExpeditionState(progress, territoryManager.ActiveTerritory);
            CurrentWave = Mathf.Max(1, progress.CurrentWave);
            BestWaveReached = Mathf.Max(1, progress.HighestWaveReached);
            EnemiesRequiredThisWave = 0;
            DefeatedEnemiesInWave = 0;
            StartWave(CurrentWave);
            return true;
        }

        /// <summary>
        /// Development-only helper used by debug harnesses to move the active
        /// expedition to an exact wave while keeping the historical record intact.
        /// The caller must cancel the current encounter before invoking this method.
        /// </summary>
        public void SetActiveWaveForDebug(int waveNumber)
        {
            TerritoryProgressData progress = ActiveProgress;
            if (progress == null)
            {
                Debug.LogWarning("[WaveManager] Cannot set a debug wave without active territory progress.", this);
                return;
            }

            int safeWave = Mathf.Max(1, waveNumber);
            progress.EnsureDefaults();

            // This is intentionally an exact assignment. SetWaveProgress/RegisterWaveReached
            // use Max semantics and therefore cannot lower the current Prestige-cycle best
            // during a debug eligibility test.
            progress.CurrentWave = safeWave;
            progress.HighestWaveThisPrestigeCycle = safeWave;
            progress.IsFarming = false;
            progress.FarmWave = safeWave;
            progress.BlockedBossWave = 0;
            progress.BossRetryCount = 0;
            progress.FarmVictoriesSinceBossFailure = 0;

            CurrentWave = safeWave;
            BestWaveReached = Mathf.Max(1, progress.HighestWaveReached);
            EnemiesRequiredThisWave = 0;
            DefeatedEnemiesInWave = 0;

            TerritoryManager.Instance?.PersistActiveProgress(false);
            StartWave(safeWave);
        }

        public void ResetActiveTerritoryAfterPrestige()
        {
            TerritoryProgressData progress = ActiveProgress;
            if (progress == null)
            {
                Debug.LogWarning("[WaveManager] Cannot rebuild the expedition after Prestige without active territory progress.", this);
                return;
            }

            progress.EnsureDefaults();
            CurrentWave = 1;
            BestWaveReached = Mathf.Max(1, progress.HighestWaveReached);
            EnemiesRequiredThisWave = 0;
            DefeatedEnemiesInWave = 0;
            StartWave(1);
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

            TerritoryProgressData progress = ActiveProgress;
            TerritoryDefinition territory = ActiveTerritory;

            if (progress == null || territory == null)
            {
                StartWave(CurrentWave + 1);
                return;
            }

            if (IsBossWave)
            {
                int clearedBossWave = CurrentWave;

                if (progress.IsFarming && progress.BlockedBossWave == clearedBossWave)
                    progress.ClearBossBlock(clearedBossWave);
                else
                    progress.SetWaveProgress(clearedBossWave + 1, Mathf.Max(BestWaveReached, clearedBossWave));

                BestWaveReached = Mathf.Max(BestWaveReached, clearedBossWave);
                TerritoryManager.Instance.PersistActiveProgress(true);
                StartWave(clearedBossWave + 1);
                return;
            }

            if (progress.IsFarming)
            {
                progress.RegisterFarmVictory();
                int requiredFarmVictories = Mathf.Max(1, territory.FarmVictoriesBeforeBossRetry);

                if (progress.FarmVictoriesSinceBossFailure >= requiredFarmVictories)
                {
                    int bossWave = progress.BlockedBossWave;
                    progress.BeginBossRetry();
                    TerritoryManager.Instance.PersistActiveProgress(true);
                    StartWave(bossWave);
                }
                else
                {
                    TerritoryManager.Instance.PersistActiveProgress(true);
                    StartWave(progress.FarmWave);
                }

                return;
            }

            StartWave(CurrentWave + 1);
        }

        public void HandleBossEscape(int bossWave)
        {
            TerritoryProgressData progress = ActiveProgress;

            if (progress == null)
            {
                StartWave(Mathf.Max(1, bossWave - 1));
                return;
            }

            TerritoryDefinition territory = ActiveTerritory;

            if (territory == null)
            {
                StartWave(Mathf.Max(1, bossWave - 1));
                return;
            }

            if (progress.IsFarming &&
                progress.BlockedBossWave > 0 &&
                progress.BlockedBossWave != bossWave)
            {
                Debug.LogWarning(
                    $"[WaveManager] Ignored boss escape from wave {bossWave} while " +
                    $"farming for blocked boss {progress.BlockedBossWave}. " +
                    "The expedition state was reconciled instead.",
                    this);

                ReconcileExpeditionState(progress, territory);
                TerritoryManager.Instance.PersistActiveProgress(true);
                StartWave(progress.CurrentWave);
                return;
            }

            int farmWave = territory.GetPreviousFarmableWave(bossWave);
            progress.EnterBossFarm(bossWave, farmWave);
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null && !(save.Balance.Current.Stall?.BossWave > 0))
            {
                var heroes = FindAnyObjectByType<Characters.HeroSpawner>();
                save.Balance.RecordStall(save, progress, heroes?.Database, "En vivo");
            }
            CurrentWave = progress.FarmWave;
            TerritoryManager.Instance.PersistActiveProgress(true);

            if (logExpeditionState)
            {
                Debug.Log(
                    $"[WaveManager] Boss wave {bossWave} blocked. " +
                    $"Auto-farming wave {progress.FarmWave}. Retry #{progress.BossRetryCount}.",
                    this);
            }

            StartWave(progress.FarmWave);
        }

        private void ReconcileExpeditionState(
            TerritoryProgressData progress,
            TerritoryDefinition territory)
        {
            if (progress == null || territory == null || !progress.IsFarming)
                return;

            int blockedBossWave = progress.BlockedBossWave;

            // Territory data can change during development or live content updates.
            // Never keep a stale farm lock pointing to a wave that is no longer a boss.
            if (blockedBossWave <= 1 || !territory.IsBossWave(blockedBossWave))
            {
                int resumeWave = Mathf.Max(1, progress.CurrentWave);
                progress.CancelBossFarm(resumeWave);

                if (logExpeditionState)
                {
                    Debug.LogWarning(
                        $"[WaveManager] Cleared stale boss farm state. " +
                        $"Wave {blockedBossWave} is not a boss under the current territory rules.",
                        this);
                }

                return;
            }

            int expectedFarmWave = territory.GetPreviousFarmableWave(blockedBossWave);
            progress.FarmWave = expectedFarmWave;

            // Preserve an in-progress boss retry; otherwise return to the valid farm wave.
            if (progress.CurrentWave != blockedBossWave)
                progress.CurrentWave = expectedFarmWave;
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
            string mode = IsBossWave ? "Boss" : IsFarming ? "Farm" : "Progression";

            Debug.Log(
                $"[WaveManager] Territory '{territoryId}' wave {CurrentWave} started. " +
                $"Mode: {mode}. Expected enemies: {EnemiesRequiredThisWave}.",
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
                TerritoryProgressData progress = territoryManager.ActiveProgress;

                if (progress != null)
                {
                    progress.RegisterWaveReached(CurrentWave);
                    progress.HighestWaveReached = Mathf.Max(progress.HighestWaveReached, BestWaveReached);
                    territoryManager.PersistActiveProgress(writeToDisk);
                }

                return;
            }

            SaveManager saveManager = SaveManager.Instance;
            if (saveManager == null || saveManager.CurrentSave == null)
                return;

            SaveData saveData = saveManager.CurrentSave;
            saveData.EnsureDefaults();
            saveData.CombatProgress ??= new CombatProgressData();
            saveData.CombatProgress.SetCurrentWave(CurrentWave);
            saveData.CurrentStage = CurrentWave;

            if (writeToDisk)
                saveManager.TrySave(logSuccess: !SaveManager.IsApplicationQuitting);
        }

        private void OnApplicationQuit()
        {
            SaveWaveProgressIfNeeded(true);
        }
    }
}
