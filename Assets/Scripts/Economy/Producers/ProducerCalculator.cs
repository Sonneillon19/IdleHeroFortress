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

            double multiplier = 1d + (level - 1) * (double)definition.ProductionGrowthPerLevel;
            if (definition.BuildingId == "mine")
            {
                // Serialized float growth can leave a whole rate just below its target.
                // Normalize before the production pipeline floors earned gold.
                multiplier = System.Math.Round(multiplier, 5);
                int cycles = SaveManager.Instance?.CurrentSave?.TotalPrestigeCount ?? 0;
                multiplier *= TerritoryPrestigeProgressData.ProductionMultiplier(cycles);
            }
            return (float)(definition.BaseProductionPerSecond * multiplier);
        }

        public static int GetUpgradeCost(ProducerDefinition definition, int currentLevel)
        {
            if (definition == null || currentLevel <= 0)
                return 0;

            int steps = Mathf.Max(0, currentLevel - 1);
            bool mine = definition.BuildingId == "mine";
            int offset = definition.StartsUnlocked ? 0 : 1;
            int exponentialSteps = mine ? 20 - offset : 8;
            int earlySteps = Mathf.Min(steps, exponentialSteps);
            double cost = definition.BaseUpgradeCost * System.Math.Pow(definition.UpgradeCostGrowth, earlySteps);
            if (mine)
            {
                // The first miner starts at 25. Hired miners start one step later, at 28.
                // Round the shared curve before scaling it to each miner's first price.
                double unit = System.Math.Floor(25d * System.Math.Pow(definition.UpgradeCostGrowth, earlySteps + offset));
                double initialUnit = System.Math.Floor(25d * System.Math.Pow(definition.UpgradeCostGrowth, offset));
                cost = definition.BaseUpgradeCost * unit / initialUnit;
            }
            cost *= 1d + Mathf.Max(0, steps - exponentialSteps) / 2500d;
            // Preserve the early game and let each miner scale independently at higher levels.
            cost += (double)definition.ExtraCostPerLevelAfter100 * Mathf.Max(0, currentLevel - 100);
            if (mine)
            {
                cost *= UpgradeBatch.LateGameMultiplier(currentLevel);
                // Soften high-tier costs beyond the measured prices.
                const double threshold = 120_000_000d;
                const double allowance = 80_000_000d;
                if (cost > threshold)
                    cost = threshold + allowance * (cost - threshold) / (cost - threshold + allowance);
            }
            return (int)System.Math.Clamp(System.Math.Ceiling(cost), 1d, int.MaxValue);
        }

        public static int GetBatchCount(ProducerDefinition definition, int level, int quantity)
        {
            return UpgradeBatch.Count(level, definition.MaxLevel, quantity);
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
