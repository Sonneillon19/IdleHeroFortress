using UnityEngine;

namespace IdleHeroFortress.Economy.Production
{
    public static class ProductionCalculator
    {
        public static float GetProductionPerSecond(ProductionBuildingDefinition definition, int level)
        {
            if (definition == null || level <= 0)
                return 0f;

            float multiplier = 1f + ((level - 1) * definition.ProductionGrowthPerLevel);
            return definition.BaseProductionPerSecond * multiplier;
        }

        public static int GetUpgradeCost(ProductionBuildingDefinition definition, int currentLevel)
        {
            if (definition == null || currentLevel <= 0)
                return 0;

            float cost = definition.BaseUpgradeCost * Mathf.Pow(definition.UpgradeCostGrowth, currentLevel - 1);
            return Mathf.CeilToInt(cost);
        }

        public static bool IsMaxLevel(ProductionBuildingDefinition definition, int level)
        {
            if (definition == null)
                return true;

            return level >= definition.MaxLevel;
        }
    }
}
