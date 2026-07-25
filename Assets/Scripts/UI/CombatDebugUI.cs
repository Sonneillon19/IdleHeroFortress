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

        [Header("Enemy Counter")]
        [Tooltip("Refreshes the visible alive-enemy count because registry changes are scene-local and frequent.")]
        [Min(0.05f)]
        [SerializeField] private float enemyRefreshInterval = 0.2f;
        [SerializeField] private bool appendEncounterRemaining;

        private float enemyRefreshTimer;

        private void OnEnable()
        {
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Subscribe<WaveProgressChangedEvent>(OnWaveProgressChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Unsubscribe<WaveProgressChangedEvent>(OnWaveProgressChanged);
        }

        private void Start()
        {
            RefreshAll();
        }

        private void Update()
        {
            enemyRefreshTimer += Time.unscaledDeltaTime;
            if (enemyRefreshTimer < enemyRefreshInterval)
                return;

            enemyRefreshTimer = 0f;
            UpdateEnemyCount();
        }

        private void OnGoldChanged(GoldChangedEvent eventData)
        {
            UpdateGold(eventData.NewGold);
        }

        private void OnWaveProgressChanged(WaveProgressChangedEvent eventData)
        {
            if (waveText != null)
                waveText.text = $"Wave: {eventData.Wave}";

            UpdateEnemyCount();
            UpdateGoldFromSave();
        }

        private void RefreshAll()
        {
            UpdateWaveInfo();
            UpdateEnemyCount();
            UpdateGoldFromSave();
        }

        private void UpdateWaveInfo()
        {
            if (waveManager == null)
                return;

            if (waveText != null)
                waveText.text = $"Wave: {waveManager.CurrentWave}";
        }

        private void UpdateEnemyCount()
        {
            if (enemiesText == null)
                return;

            int alive = CountAliveEnemies();

            if (appendEncounterRemaining && waveManager != null)
                enemiesText.text = $"Alive: {alive} | Remaining: {waveManager.EnemiesRemainingThisWave}";
            else
                enemiesText.text = $"Enemies: {alive}";
        }

        private static int CountAliveEnemies()
        {
            CombatRegistry registry = CombatRegistry.Instance;
            if (registry == null)
                return 0;

            int alive = 0;
            var enemies = registry.Enemies;

            for (int i = 0; i < enemies.Count; i++)
            {
                HealthComponent enemy = enemies[i];
                if (enemy != null && enemy.isActiveAndEnabled && enemy.IsAlive)
                    alive++;
            }

            return alive;
        }

        private void UpdateGoldFromSave()
        {
            int gold = 0;

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
                gold = SaveManager.Instance.CurrentSave.Gold;

            UpdateGold(gold);
        }

        private void UpdateGold(int goldAmount)
        {
            if (goldText != null)
                goldText.text = $"Gold: {goldAmount}";
        }
    }
}
