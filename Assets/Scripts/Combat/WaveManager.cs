using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    public sealed class WaveManager : MonoBehaviour
    {
        [Header("Wave Settings")]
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

        // Kept for compatibility. It represents enemies already resolved this wave,
        // whether defeated or removed after reaching the base.
        public int DefeatedEnemiesInWave { get; private set; }
        public int ProcessedEnemiesInWave => DefeatedEnemiesInWave;
        public int EnemiesRemainingThisWave => Mathf.Max(
            0,
            EnemiesRequiredThisWave - ProcessedEnemiesInWave
        );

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
            LoadWaveProgress();
            StartWave(CurrentWave);
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            ResolveEnemy("defeated");
        }

        private void OnEnemyReachedBase(EnemyReachedBaseEvent eventData)
        {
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

            Debug.Log(
                $"[WaveManager] Wave {CurrentWave} started. " +
                $"Enemies: {EnemiesRequiredThisWave}. Best wave: {BestWaveReached}"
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
            int safeInterval = Mathf.Max(1, enemiesIncreaseEveryWaves);
            int extraEnemies = (waveNumber - 1) / safeInterval;
            int totalEnemies = baseEnemiesPerWave + extraEnemies;
            return Mathf.Min(totalEnemies, maxEnemiesPerWave);
        }

        private void LoadWaveProgress()
        {
            if (!saveWaveProgress || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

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
            if (!saveWaveProgress || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            SaveData saveData = SaveManager.Instance.CurrentSave;
            saveData.EnsureDefaults();

            if (saveData.CombatProgress == null)
                saveData.CombatProgress = new CombatProgressData();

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
