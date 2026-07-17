using IdleHeroFortress.Equipment.Runtime;
using UnityEngine;

namespace IdleHeroFortress.Characters.Runtime
{
    public static class HeroRuntimeStatsCalculator
    {
        private const int DamagePerLevel = 5;
        private const int HealthPerLevel = 20;
        private const int BaseUpgradeCost = 25;

        /// <summary>
        /// Compatibility overload for contexts that do not resolve a concrete hero loadout.
        /// </summary>
        public static HeroRuntimeStats Calculate(HeroDefinition definition, int level)
        {
            return Calculate(definition, level, null);
        }

        /// <summary>
        /// Builds a fresh stat snapshot from definition, progression and equipment.
        /// No value is accumulated onto a previous snapshot.
        /// </summary>
        public static HeroRuntimeStats Calculate(
            HeroDefinition definition,
            int level,
            string heroId)
        {
            int safeLevel = Mathf.Max(1, level);

            if (definition == null)
            {
                return new HeroRuntimeStats(
                    safeLevel,
                    1,
                    0,
                    1f,
                    0f,
                    CalculateUpgradeCost(safeLevel)
                );
            }

            EquipmentStatTotals equipmentStats = EquipmentStatResolver.Resolve(heroId);

            int baseHealth = definition.BaseHealth + ((safeLevel - 1) * HealthPerLevel);
            int baseDamage = definition.BaseDamage + ((safeLevel - 1) * DamagePerLevel);

            return new HeroRuntimeStats(
                safeLevel,
                Mathf.Max(1, baseHealth + equipmentStats.HealthFlat),
                Mathf.Max(0, baseDamage + equipmentStats.DamageFlat),
                equipmentStats.ApplyAttackCooldown(definition.AttackCooldown),
                Mathf.Max(0f, definition.AttackRange + equipmentStats.AttackRangeFlat),
                CalculateUpgradeCost(safeLevel)
            );
        }

        public static int CalculateUpgradeCost(int level)
        {
            return BaseUpgradeCost * Mathf.Max(1, level);
        }
    }
}
