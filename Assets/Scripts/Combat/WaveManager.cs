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

        public int CurrentWave { get; private set; } = 1;
        public int DefeatedEnemiesInWave { get; private set; }

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void Start()
        {
            StartWave(CurrentWave);
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            DefeatedEnemiesInWave++;

            Debug.Log($"[WaveManager] Enemy defeated {DefeatedEnemiesInWave}/{enemiesPerWave}");

            if (DefeatedEnemiesInWave >= enemiesPerWave)
            {
                AdvanceWave();
            }
        }

        private void StartWave(int waveNumber)
        {
            DefeatedEnemiesInWave = 0;

            EventBus.Publish(new WaveStartedEvent(waveNumber));

            Debug.Log($"[WaveManager] Wave {waveNumber} started.");
        }

        private void AdvanceWave()
        {
            CurrentWave++;
            StartWave(CurrentWave);
        }
    }
}