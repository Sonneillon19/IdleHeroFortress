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
            stats.AttackDamage = GetAttackDamage(definition, context);
            stats.GoldReward = GetScaledGold(definition, context);
            healthComponent.ResetHealth();

            Debug.Log(
                $"[EnemyScaling] {definition.DisplayName} | Territory {context.TerritoryId} | " +
                $"Wave {context.WaveNumber} | HP {stats.MaxHealth} | Gold {stats.GoldReward}",
                this);
        }

        // Stationary enemies lunge from the opposite formation without moving their root.
        internal static float ExpeditionRange(float range) => Mathf.Max(10f, range);

        internal static int GetAttackDamage(EnemyDefinition definition, EncounterContext context)
        {
            // Travel resets hero levels. Ramp up the first waves so a new party
            // can farm even when the territory's starting enemies have high base damage.
            double growth = 1d + (context.WaveNumber - 1) * 0.01d;
            double baseDamage = System.Math.Min(definition.AttackDamage, context.WaveNumber);
            double damage = baseDamage * growth * context.EnemyHealthMultiplier;
            return (int)System.Math.Clamp(System.Math.Round(damage), 0d, int.MaxValue);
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

        internal long GetScaledGold(EnemyDefinition definition, EncounterContext context)
        {
            int waveOffset = Mathf.Max(0, context.WaveNumber - 1);
            double gold = definition.GoldReward + (double)waveOffset * goldPerWave;
            double scaled = System.Math.Round(gold * context.GoldRewardMultiplier);
            return scaled >= long.MaxValue ? long.MaxValue : (long)System.Math.Max(0d, scaled);
        }

        public void ApplyWaveScaling(int waveNumber)
        {
            if (healthComponent == null)
                healthComponent = GetComponent<HealthComponent>();

            CombatStats stats = healthComponent?.GetStats();

            if (stats == null)
                return;

            stats.MaxHealth = 50 + ((Mathf.Max(1, waveNumber) - 1) * healthPerWave);
            stats.GoldReward = 10L + (long)(Mathf.Max(1, waveNumber) - 1) * goldPerWave;
            healthComponent.ResetHealth();
        }
    }
}
