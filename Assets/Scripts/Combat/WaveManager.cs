using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Controls basic wave progression for the combat sandbox.
    /// </summary>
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
        public int DefeatedEnemiesInWave { get; private set; }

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
            DefeatedEnemiesInWave++;

            Debug.Log($"[WaveManager] Enemy defeated {DefeatedEnemiesInWave}/{EnemiesRequiredThisWave}");

            if (DefeatedEnemiesInWave >= EnemiesRequiredThisWave)
            {
                AdvanceWave();
            }
        }

        private void StartWave(int waveNumber)
        {
            CurrentWave = Mathf.Max(1, waveNumber);
            BestWaveReached = Mathf.Max(BestWaveReached, CurrentWave);

            EnemiesRequiredThisWave = CalculateEnemiesForWave(CurrentWave);
            DefeatedEnemiesInWave = 0;

            SaveWaveProgressIfNeeded(saveOnWaveStart);

            EventBus.Publish(new WaveStartedEvent(CurrentWave));

            Debug.Log($"[WaveManager] Wave {CurrentWave} started. Best wave: {BestWaveReached}");
        }

        private void AdvanceWave()
        {
            StartWave(CurrentWave + 1);
        }
        private int CalculateEnemiesForWave(int waveNumber)
        {
            int extraEnemies = (waveNumber - 1) / enemiesIncreaseEveryWaves;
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

        private void OnEnemyReachedBase(EnemyReachedBaseEvent eventData)
        {
            DefeatedEnemiesInWave++;

            Debug.Log(
                $"[WaveManager] Enemy reached base. Progress {DefeatedEnemiesInWave}/{EnemiesRequiredThisWave}"
            );

            if (DefeatedEnemiesInWave >= EnemiesRequiredThisWave)
            {
                AdvanceWave();
            }
        }
    }
}