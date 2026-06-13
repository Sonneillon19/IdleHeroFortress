using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    public sealed class WaveManager : MonoBehaviour
    {
        [Header("Wave Settings")]
        [SerializeField] private int baseEnemiesPerWave = 3;
        [SerializeField] private int maxEnemiesPerWave = 50;
        [SerializeField] private int enemiesIncreaseEveryWaves = 2;
        [SerializeField] private int bossEveryWaves = 10;

        public int CurrentWave { get; private set; } = 1;
        public int DefeatedEnemiesInWave { get; private set; }
        public int EnemiesRequiredThisWave { get; private set; }

        public bool IsBossWave => bossEveryWaves > 0 && CurrentWave % bossEveryWaves == 0;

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
            DefeatedEnemiesInWave = 0;
            EnemiesRequiredThisWave = CalculateEnemiesForWave(waveNumber);

            EventBus.Publish(new WaveStartedEvent(waveNumber));

            Debug.Log($"[WaveManager] Wave {waveNumber} started. Enemies: {EnemiesRequiredThisWave}");
        }

        private void AdvanceWave()
        {
            CurrentWave++;
            StartWave(CurrentWave);
        }

        private int CalculateEnemiesForWave(int waveNumber)
        {
            int extraEnemies = (waveNumber - 1) / enemiesIncreaseEveryWaves;
            int totalEnemies = baseEnemiesPerWave + extraEnemies;

            return Mathf.Min(totalEnemies, maxEnemiesPerWave);
        }
        private void OnEnemyReachedBase(EnemyReachedBaseEvent eventData)
        {
            DefeatedEnemiesInWave++;

            Debug.Log(
                $"[WaveManager] Enemy reached base. Wave progress {DefeatedEnemiesInWave}/{EnemiesRequiredThisWave}"
            );

            if (DefeatedEnemiesInWave >= EnemiesRequiredThisWave)
            {
                AdvanceWave();
            }
        }
    }
}