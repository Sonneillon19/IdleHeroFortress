using System.Collections;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class CombatDebugUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WaveManager waveManager;

        [Header("Labels")]
        [SerializeField] private TMP_Text territoryText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text enemiesText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private string wavePrefix = "Wave: ";
        [SerializeField] private string goldPrefix = "Gold: ";

        [Header("Wave Text Feedback")]
        [SerializeField] private bool animateWaveText = true;
        [Min(0.05f)] [SerializeField] private float wavePulseDuration = 0.28f;
        [Range(1f, 1.5f)] [SerializeField] private float wavePulseScale = 1.18f;
        [SerializeField] private Color regularWaveColor = Color.white;
        [SerializeField] private Color bossWaveColor = new Color(1f, 0.45f, 0.2f, 1f);

        [Header("Enemy Counter")]
        [Tooltip("Refreshes the visible alive-enemy count because registry changes are scene-local and frequent.")]
        [Min(0.05f)]
        [SerializeField] private float enemyRefreshInterval = 0.2f;
        [SerializeField] private bool appendEncounterRemaining;

        private float enemyRefreshTimer;
        private Coroutine wavePulseRoutine;
        private Vector3 waveBaseScale = Vector3.one;
        private Color waveBaseColor = Color.white;

        private void Awake()
        {
            if (waveText != null)
            {
                waveBaseScale = waveText.rectTransform.localScale;
                waveBaseColor = waveText.color;
                regularWaveColor = waveBaseColor;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Subscribe<WaveProgressChangedEvent>(OnWaveProgressChanged);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Subscribe<TerritoryChangedEvent>(OnTerritoryChanged);
            RefreshAll();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Unsubscribe<WaveProgressChangedEvent>(OnWaveProgressChanged);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Unsubscribe<TerritoryChangedEvent>(OnTerritoryChanged);

            if (wavePulseRoutine != null)
                StopCoroutine(wavePulseRoutine);

            ResetWaveTextVisual();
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
                waveText.text = $"{wavePrefix}{eventData.Wave}";

            UpdateEnemyCount();
            UpdateGoldFromSave();
        }

        private void OnWaveStarted(WaveStartedEvent eventData)
        {
            if (waveText == null)
                return;

            waveText.text = $"{wavePrefix}{eventData.WaveNumber}";
            bool isBossWave = waveManager != null && waveManager.IsBossWave;
            waveText.color = isBossWave ? bossWaveColor : regularWaveColor;

            if (!animateWaveText)
                return;

            if (wavePulseRoutine != null)
                StopCoroutine(wavePulseRoutine);

            wavePulseRoutine = StartCoroutine(WavePulseRoutine());
        }

        private IEnumerator WavePulseRoutine()
        {
            RectTransform rect = waveText.rectTransform;
            float elapsed = 0f;
            Vector3 peakScale = waveBaseScale * wavePulseScale;

            while (elapsed < wavePulseDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.Clamp01(elapsed / wavePulseDuration);
                float pulse = Mathf.Sin(normalized * Mathf.PI);
                rect.localScale = Vector3.LerpUnclamped(waveBaseScale, peakScale, pulse);
                yield return null;
            }

            rect.localScale = waveBaseScale;
            wavePulseRoutine = null;
        }

        private void RefreshAll()
        {
            UpdateTerritory();
            UpdateWaveInfo();
            UpdateEnemyCount();
            UpdateGoldFromSave();
        }

        private void OnTerritoryChanged(TerritoryChangedEvent _)
        {
            UpdateTerritory();
        }

        private void UpdateTerritory()
        {
            if (territoryText != null)
                territoryText.text = TerritoryManager.Instance?.ActiveTerritory?.DisplayName ?? "—";
        }

        private void UpdateWaveInfo()
        {
            if (waveManager == null)
                return;

            if (waveText != null)
            {
                waveText.text = $"{wavePrefix}{waveManager.CurrentWave}";
                waveText.color = waveManager.IsBossWave ? bossWaveColor : regularWaveColor;
            }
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
                goldText.text = $"{goldPrefix}{ResourceAmountFormatter.FormatAmount(goldAmount)}";
        }

        private void ResetWaveTextVisual()
        {
            if (waveText == null)
                return;

            waveText.rectTransform.localScale = waveBaseScale;
            waveText.color = waveBaseColor;
        }
    }
}
