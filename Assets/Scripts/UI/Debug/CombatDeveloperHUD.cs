using IdleHeroFortress.Combat;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI.Debugging
{
    /// <summary>
    /// Development-only runtime metrics. Disable or remove the GameObject for release builds.
    /// </summary>
    public sealed class CombatDeveloperHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private TMP_Text metricsText;

        [Header("Refresh")]
        [Min(0.05f)]
        [SerializeField] private float refreshInterval = 0.25f;
        [SerializeField] private bool showFps = true;

        private float refreshTimer;
        private float fpsSmoothing = 60f;

        private void Update()
        {
            float unscaledDelta = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            fpsSmoothing = Mathf.Lerp(fpsSmoothing, 1f / unscaledDelta, 0.08f);

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < refreshInterval)
                return;

            refreshTimer = 0f;
            Refresh();
        }

        [ContextMenu("Refresh Now")]
        public void Refresh()
        {
            if (metricsText == null)
                return;

            int aliveEnemies = CountAliveEnemies();
            int activeHeroes = CountAliveHeroes();
            int wave = waveManager != null ? waveManager.CurrentWave : 0;
            int planned = waveManager != null ? waveManager.EnemiesRequiredThisWave : 0;
            int defeated = waveManager != null ? waveManager.DefeatedEnemiesInWave : 0;
            int unresolved = waveManager != null ? waveManager.EnemiesRemainingThisWave : 0;

            string fpsLine = showFps ? $"\nFPS: {Mathf.RoundToInt(fpsSmoothing)}" : string.Empty;
            metricsText.text =
                $"DEV COMBAT\n" +
                $"Wave: {wave}\n" +
                $"Alive enemies: {aliveEnemies}\n" +
                $"Alive heroes: {activeHeroes}\n" +
                $"Planned: {planned}\n" +
                $"Defeated: {defeated}\n" +
                $"Unresolved: {unresolved}" +
                fpsLine;
        }

        private static int CountAliveEnemies()
        {
            CombatRegistry registry = CombatRegistry.Instance;
            if (registry == null)
                return 0;

            int count = 0;
            var enemies = registry.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                HealthComponent enemy = enemies[i];
                if (enemy != null && enemy.isActiveAndEnabled && enemy.IsAlive)
                    count++;
            }

            return count;
        }

        private static int CountAliveHeroes()
        {
            CombatRegistry registry = CombatRegistry.Instance;
            if (registry == null)
                return 0;

            int count = 0;
            var heroes = registry.Heroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                HealthComponent hero = heroes[i];
                if (hero != null && hero.isActiveAndEnabled && hero.IsAlive)
                    count++;
            }

            return count;
        }
    }
}
