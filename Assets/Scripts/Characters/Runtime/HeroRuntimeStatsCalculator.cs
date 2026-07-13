using UnityEngine;

namespace IdleHeroFortress.Characters.Runtime
{
    public static class HeroRuntimeStatsCalculator
    {
        private const int DamagePerLevel = 5;
        private const int HealthPerLevel = 20;
        private const int BaseUpgradeCost = 25;

        public static HeroRuntimeStats Calculate(HeroDefinition definition, int level)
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

            return new HeroRuntimeStats(
                safeLevel,
                Mathf.Max(1, definition.BaseHealth + ((safeLevel - 1) * HealthPerLevel)),
                Mathf.Max(0, definition.BaseDamage + ((safeLevel - 1) * DamagePerLevel)),
                Mathf.Max(0.01f, definition.AttackCooldown),
                Mathf.Max(0f, definition.AttackRange),
                CalculateUpgradeCost(safeLevel)
            );
        }

        public static int CalculateUpgradeCost(int level)
        {
            return BaseUpgradeCost * Mathf.Max(1, level);
        }
    }
}
