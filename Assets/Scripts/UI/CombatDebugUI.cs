using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class CombatDebugUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WaveManager waveManager;

        [Header("Labels")]
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text enemiesText;
        [SerializeField] private TMP_Text goldText;

        private void OnEnable()
        {
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void Start()
        {
            RefreshAll();
        }

        private void OnGoldChanged(GoldChangedEvent eventData)
        {
            UpdateGold(eventData.NewGold);
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            UpdateWaveInfo();
            UpdateGoldFromSave();
        }

        private void OnWaveStarted(WaveStartedEvent eventData)
        {
            UpdateWaveInfo();
            UpdateGoldFromSave();
        }

        private void RefreshAll()
        {
            UpdateWaveInfo();
            UpdateGoldFromSave();
        }

        private void UpdateWaveInfo()
        {
            if (waveManager == null)
                return;

            if (waveText != null)
            {
                waveText.text = $"Wave: {waveManager.CurrentWave}";
            }

            if (enemiesText != null)
            {
                enemiesText.text = $"Enemies: {waveManager.DefeatedEnemiesInWave}";
            }
        }

        private void UpdateGoldFromSave()
        {
            int gold = 0;

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                gold = SaveManager.Instance.CurrentSave.Gold;
            }

            UpdateGold(gold);
        }

        private void UpdateGold(int goldAmount)
        {
            if (goldText != null)
            {
                goldText.text = $"Gold: {goldAmount}";
            }
        }
    }
}