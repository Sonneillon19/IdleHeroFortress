using IdleHeroFortress.Combat;
using IdleHeroFortress.Gameplay.Encounters;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemyScalingComponent : MonoBehaviour
    {
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField, Min(0)] private int healthPerWave = 20;
        [SerializeField, Min(0)] private int goldPerWave = 5;

        public void ApplyEncounterScaling(
            EnemyDefinition definition,
            EncounterContext context)
        {
            if (definition == null || context == null)
                return;

            if (healthComponent == null)
                healthComponent = GetComponent<HealthComponent>();

            if (healthComponent == null)
                return;

            CombatStats stats = healthComponent.GetStats();

            if (stats == null)
                return;

            int waveOffset = Mathf.Max(0, context.WaveNumber - 1);
            float healthMultiplier = context.EnemyHealthMultiplier;

            if (context.IsBoss)
                healthMultiplier *= context.BossHealthMultiplier;

            int scaledHealth = Mathf.RoundToInt(
                (definition.MaxHealth + waveOffset * healthPerWave) * healthMultiplier
            );

            int scaledGold = Mathf.RoundToInt(
                (definition.GoldReward + waveOffset * goldPerWave) * context.GoldRewardMultiplier
            );

            stats.MaxHealth = Mathf.Max(1, scaledHealth);
            stats.GoldReward = Mathf.Max(0, scaledGold);
            healthComponent.ResetHealth();

            Debug.Log(
                $"[EnemyScaling] {definition.DisplayName} | Territory {context.TerritoryId} | " +
                $"Wave {context.WaveNumber} | HP {stats.MaxHealth} | Gold {stats.GoldReward}",
                this);
        }

        public void ApplyWaveScaling(int waveNumber)
        {
            if (healthComponent == null)
                healthComponent = GetComponent<HealthComponent>();

            CombatStats stats = healthComponent?.GetStats();

            if (stats == null)
                return;

            stats.MaxHealth = 50 + ((Mathf.Max(1, waveNumber) - 1) * healthPerWave);
            stats.GoldReward = 10 + ((Mathf.Max(1, waveNumber) - 1) * goldPerWave);
            healthComponent.ResetHealth();
        }
    }
}
