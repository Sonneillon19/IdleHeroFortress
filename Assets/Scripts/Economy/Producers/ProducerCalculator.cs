using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;
using IdleHeroFortress.Progression;

namespace IdleHeroFortress.Economy.Producers
{
    public static class ProducerCalculator
    {
        public static float GetProductionPerSecond(ProducerDefinition definition, int level)
        {
            if (definition == null || level <= 0)
                return 0f;

            float multiplier = 1f + ((level - 1) * definition.ProductionGrowthPerLevel);
            if (definition.BuildingId == "mine")
            {
                int cycles = SaveManager.Instance?.CurrentSave?.TotalPrestigeCount ?? 0;
                multiplier *= TerritoryPrestigeProgressData.ProductionMultiplier(cycles);
            }
            return definition.BaseProductionPerSecond * multiplier;
        }

        public static int GetUpgradeCost(ProducerDefinition definition, int currentLevel)
        {
            if (definition == null || currentLevel <= 0)
                return 0;

            int steps = Mathf.Max(0, currentLevel - 1);
            // Keep early prices, then grow linearly so even a late x1000 fits the gold wallet.
            const int exponentialSteps = 8;
            double cost = definition.BaseUpgradeCost * System.Math.Pow(definition.UpgradeCostGrowth, Mathf.Min(steps, exponentialSteps));
            cost *= 1d + Mathf.Max(0, steps - exponentialSteps) / 2500d;
            // Preserve the early game and let each miner scale independently at higher levels.
            cost += (double)definition.ExtraCostPerLevelAfter100 * Mathf.Max(0, currentLevel - 100);
            if (definition.BuildingId == "mine")
                cost *= UpgradeBatch.LateGameMultiplier(currentLevel);
            return (int)System.Math.Clamp(System.Math.Ceiling(cost), 1d, int.MaxValue);
        }

        public static int GetBatchCount(ProducerDefinition definition, int level, int quantity)
        {
            int count = UpgradeBatch.Count(level, definition.MaxLevel, quantity);
            return UpgradeBatch.CountWithinWallet(level, count, current => GetUpgradeCost(definition, current));
        }

        public static long GetBatchCost(ProducerDefinition definition, int currentLevel, int quantity)
        {
            if (definition == null) return 0;
            int count = UpgradeBatch.Count(currentLevel, definition.MaxLevel, quantity);
            return UpgradeBatch.Total(currentLevel, count, level => GetUpgradeCost(definition, level));
        }

        public static bool IsMaxLevel(ProducerDefinition definition, int level)
        {
            if (definition == null)
                return true;

            return level >= definition.MaxLevel;
        }
    }
}
