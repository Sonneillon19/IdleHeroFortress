using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Progression.Meta;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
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
            return Calculate(definition, level, EquipmentStatResolver.Resolve(heroId),
                TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroHealthMultiplier),
                TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroAttackSpeedMultiplier),
                TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroUpgradeCostMultiplier));
        }

        internal static HeroRuntimeStats CalculateSnapshot(HeroDefinition definition, int level, SaveData save,
            TerritoryDefinition territory, TerritoryProgressData progress)
        {
            return Calculate(definition, level, EquipmentStatResolver.Resolve(definition?.HeroId, save),
                TerritoryRuntimeModifierResolver.ResolveSnapshot(territory, progress, MetaModifierType.HeroHealthMultiplier),
                TerritoryRuntimeModifierResolver.ResolveSnapshot(territory, progress, MetaModifierType.HeroAttackSpeedMultiplier),
                TerritoryRuntimeModifierResolver.ResolveSnapshot(territory, progress, MetaModifierType.HeroUpgradeCostMultiplier));
        }

        private static HeroRuntimeStats Calculate(HeroDefinition definition, int level, EquipmentStatTotals equipmentStats,
            float healthMultiplier, float attackSpeedMultiplier, float upgradeCostMultiplier)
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

            int baseHealth = definition.BaseHealth + ((safeLevel - 1) * HealthPerLevel);
            int baseDamage = definition.BaseDamage + ((safeLevel - 1) * DamagePerLevel);

            return new HeroRuntimeStats(
                safeLevel,
                Mathf.Max(1, Mathf.RoundToInt((baseHealth + equipmentStats.HealthFlat) * healthMultiplier)),
                Mathf.Max(0, baseDamage + equipmentStats.DamageFlat),
                equipmentStats.ApplyAttackCooldown(definition.AttackCooldown) / Mathf.Max(0.01f, attackSpeedMultiplier),
                Mathf.Max(0f, definition.AttackRange + equipmentStats.AttackRangeFlat),
                Mathf.Max(1, Mathf.RoundToInt(CalculateUpgradeCost(safeLevel) * upgradeCostMultiplier))
            );
        }

        public static int CalculateUpgradeCost(int level)
        {
            return BaseUpgradeCost * Mathf.Max(1, level);
        }

        public static long GetBatchCost(int level, int quantity)
        {
            int count = UpgradeBatch.Count(level, UpgradeBatch.MaxCharacterLevel, quantity);
            float multiplier = TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroUpgradeCostMultiplier);
            return UpgradeBatch.Total(level, count, current =>
                Mathf.Max(1, Mathf.RoundToInt(CalculateUpgradeCost(current) * multiplier)));
        }
    }
}
