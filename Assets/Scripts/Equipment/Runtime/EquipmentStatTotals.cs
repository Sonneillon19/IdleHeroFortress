using UnityEngine;

namespace IdleHeroFortress.Equipment.Runtime
{
    /// <summary>
    /// Aggregated equipment modifiers for a hero loadout.
    /// This is a transient runtime value and is never persisted.
    /// </summary>
    public readonly struct EquipmentStatTotals
    {
        public static EquipmentStatTotals Empty => new(0, 0, 0f, 0f);

        public readonly int HealthFlat;
        public readonly int DamageFlat;
        public readonly float AttackCooldownPercent;
        public readonly float AttackRangeFlat;

        public EquipmentStatTotals(
            int healthFlat,
            int damageFlat,
            float attackCooldownPercent,
            float attackRangeFlat)
        {
            HealthFlat = healthFlat;
            DamageFlat = damageFlat;
            AttackCooldownPercent = attackCooldownPercent;
            AttackRangeFlat = attackRangeFlat;
        }

        public float ApplyAttackCooldown(float baseCooldown)
        {
            float safeBaseCooldown = Mathf.Max(0.01f, baseCooldown);
            float reductionMultiplier = 1f - (AttackCooldownPercent / 100f);
            return Mathf.Max(0.05f, safeBaseCooldown * Mathf.Max(0.05f, reductionMultiplier));
        }
    }
}
