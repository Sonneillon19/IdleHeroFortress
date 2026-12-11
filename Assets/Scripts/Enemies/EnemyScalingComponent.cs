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

            stats.MaxHealth = GetScaledHealth(definition, context);
            stats.GoldReward = GetScaledGold(definition, context);
            healthComponent.ResetHealth();

            Debug.Log(
                $"[EnemyScaling] {definition.DisplayName} | Territory {context.TerritoryId} | " +
                $"Wave {context.WaveNumber} | HP {stats.MaxHealth} | Gold {stats.GoldReward}",
                this);
        }

        internal int GetScaledHealth(EnemyDefinition definition, EncounterContext context)
        {
            int waveOffset = Mathf.Max(0, context.WaveNumber - 1);
            float healthMultiplier = context.EnemyHealthMultiplier;

            if (context.IsBoss)
                healthMultiplier *= context.BossHealthMultiplier;

            double health = definition.MaxHealth + (double)waveOffset * healthPerWave + context.BossRotationHealthBonus;
            return (int)System.Math.Clamp(System.Math.Round(health * healthMultiplier), 1d, int.MaxValue);
        }

        internal int GetScaledGold(EnemyDefinition definition, EncounterContext context)
        {
            int waveOffset = Mathf.Max(0, context.WaveNumber - 1);
            double gold = definition.GoldReward + (double)waveOffset * goldPerWave;
            return (int)System.Math.Clamp(System.Math.Round(gold * context.GoldRewardMultiplier), 0d, int.MaxValue);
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
