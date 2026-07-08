using UnityEngine;

namespace IdleHeroFortress.Economy.Producers
{
    public static class ProducerCalculator
    {
        public static float GetProductionPerSecond(ProducerDefinition definition, int level)
        {
            if (definition == null || level <= 0)
                return 0f;

            float multiplier = 1f + ((level - 1) * definition.ProductionGrowthPerLevel);
            return definition.BaseProductionPerSecond * multiplier;
        }

        public static int GetUpgradeCost(ProducerDefinition definition, int currentLevel)
        {
            if (definition == null || currentLevel <= 0)
                return 0;

            float cost = definition.BaseUpgradeCost * Mathf.Pow(definition.UpgradeCostGrowth, currentLevel - 1);
            return Mathf.CeilToInt(cost);
        }

        public static bool IsMaxLevel(ProducerDefinition definition, int level)
        {
            if (definition == null)
                return true;

            return level >= definition.MaxLevel;
        }
    }
}
