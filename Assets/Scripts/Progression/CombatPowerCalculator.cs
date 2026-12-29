using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression
{
    public static class CombatPowerCalculator
    {
        public static int CalculateArmyPower(ArmyData armyData, HeroDatabase heroDatabase)
        {
            if (armyData == null || heroDatabase == null)
                return 0;

            int totalPower = 0;

            foreach (ArmySlot slot in armyData.Slots)
            {
                if (slot == null || !slot.HasHero)
                    continue;

                HeroDefinition definition = heroDatabase.GetHeroById(slot.HeroId);

                if (definition == null)
                    continue;

                int level = GetHeroLevel(definition.HeroId);
                totalPower += CalculateHeroPower(definition, level);
            }

            return totalPower;
        }

        public static int CalculateHeroPower(HeroDefinition definition, int level)
        {
            if (definition == null)
                return 0;

            HeroRarityStats stats = definition.Stats;
            int rank = SaveManager.Instance?.CurrentSave?.GetHeroProgress(definition.HeroId)?.SkillRank ?? 1;
            int skill = HeroSkillStats.Calculate(definition, level, rank).Power;
            float power = stats.DamageAt(level) * 2f + stats.HealthAt(level) * 0.35f + skill * 1.5f;
            int cycles = Territories.TerritoryManager.Instance?.ActiveProgress?.Prestige?.PrestigeCount ?? 0;
            return Mathf.RoundToInt(power * TerritoryPrestigeProgressData.HeroMultiplier(cycles));
        }

        private static int GetHeroLevel(string heroId)
        {
            if (SaveManager.Instance == null ||
                SaveManager.Instance.CurrentSave == null)
                return 1;

            HeroProgressData progress =
                SaveManager.Instance.CurrentSave.GetOrCreateHeroProgress(heroId);

            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }
    }
}
