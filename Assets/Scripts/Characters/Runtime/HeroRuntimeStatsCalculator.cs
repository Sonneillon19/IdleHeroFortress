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
            return Calculate(definition, level, definition?.Stats ?? default, EquipmentStatResolver.Resolve(heroId),
                TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroHealthMultiplier),
                TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroAttackSpeedMultiplier),
                TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroUpgradeCostMultiplier));
        }

        internal static HeroRuntimeStats CalculateSnapshot(HeroDefinition definition, int level, SaveData save,
            TerritoryDefinition territory, TerritoryProgressData progress)
        {
            var stats = definition != null ? HeroRarityTable.Get(definition.GetRarity(save)) : default;
            return Calculate(definition, level, stats, EquipmentStatResolver.Resolve(definition?.HeroId, save),
                TerritoryRuntimeModifierResolver.ResolveSnapshot(territory, progress, MetaModifierType.HeroHealthMultiplier),
                TerritoryRuntimeModifierResolver.ResolveSnapshot(territory, progress, MetaModifierType.HeroAttackSpeedMultiplier),
                TerritoryRuntimeModifierResolver.ResolveSnapshot(territory, progress, MetaModifierType.HeroUpgradeCostMultiplier));
        }

        private static HeroRuntimeStats Calculate(HeroDefinition definition, int level, HeroRarityStats stats, EquipmentStatTotals equipmentStats,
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
                    CalculateUpgradeCost(null, safeLevel)
                );
            }

            int baseHealth = stats.HealthAt(safeLevel);
            int baseDamage = stats.DamageAt(safeLevel);

            return new HeroRuntimeStats(
                safeLevel,
                Mathf.Max(1, Mathf.RoundToInt((baseHealth + equipmentStats.HealthFlat) * healthMultiplier)),
                Mathf.Max(0, baseDamage + equipmentStats.DamageFlat),
                equipmentStats.ApplyAttackCooldown(definition.AttackCooldown) / Mathf.Max(0.01f, attackSpeedMultiplier),
                Mathf.Max(0f, definition.AttackRange + equipmentStats.AttackRangeFlat),
                PriceForLevel(stats, safeLevel, upgradeCostMultiplier)
            );
        }

        private static int PriceForLevel(HeroRarityStats stats, int level, float multiplier)
        {
            double price = stats.UpgradeCostPerLevel * (double)Mathf.Max(1, level) * multiplier;
            return (int)System.Math.Clamp(System.Math.Round(price * UpgradeBatch.LateGameMultiplier(level)), 1d, int.MaxValue);
        }

        public static int CalculateUpgradeCost(HeroDefinition definition, int level)
        {
            HeroRarityStats stats = definition != null ? definition.Stats : HeroRarityTable.Get(HeroRarity.Common);
            return PriceForLevel(stats, level, 1f);
        }

        public static int GetBatchCount(HeroDefinition definition, int level, int quantity)
        {
            if (definition == null) return 0;
            int count = UpgradeBatch.Count(level, UpgradeBatch.MaxCharacterLevel, quantity);
            HeroRarityStats stats = definition.Stats;
            float multiplier = TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroUpgradeCostMultiplier);
            return UpgradeBatch.CountWithinWallet(level, count, current => PriceForLevel(stats, current, multiplier));
        }

        public static long GetBatchCost(HeroDefinition definition, int level, int quantity)
        {
            if (definition == null) return 0;
            int count = UpgradeBatch.Count(level, UpgradeBatch.MaxCharacterLevel, quantity);
            HeroRarityStats stats = definition.Stats;
            float multiplier = TerritoryRuntimeModifierResolver.ResolveActive(MetaModifierType.HeroUpgradeCostMultiplier);
            return UpgradeBatch.Total(level, count, current => PriceForLevel(stats, current, multiplier));
        }
    }
}
