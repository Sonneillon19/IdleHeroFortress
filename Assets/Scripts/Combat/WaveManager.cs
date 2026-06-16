using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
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

        public int EnemiesRequiredThisWave { get; private set; }
        public int CurrentWave { get; private set; } = 1;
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
            StartWave(CurrentWave);
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            DefeatedEnemiesInWave++;

            Debug.Log($"[WaveManager] Enemy defeated {DefeatedEnemiesInWave}/{enemiesPerWave}");

        if (DefeatedEnemiesInWave >= EnemiesRequiredThisWave)
        {
            AdvanceWave();
        }
        }

        private void StartWave(int waveNumber)
        {
            EnemiesRequiredThisWave = CalculateEnemiesForWave(waveNumber);
            
            DefeatedEnemiesInWave = 0;

            EventBus.Publish(new WaveStartedEvent(waveNumber));

            Debug.Log($"[WaveManager] Wave {waveNumber} started.");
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
                $"[WaveManager] Enemy reached base. Progress {DefeatedEnemiesInWave}/{EnemiesRequiredThisWave}"
            );

            if (DefeatedEnemiesInWave >= EnemiesRequiredThisWave)
            {
                AdvanceWave();
            }
        }
    }
}