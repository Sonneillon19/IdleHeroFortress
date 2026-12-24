using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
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

            int safeLevel = Mathf.Max(1, level);

            float basePower =
                definition.BaseDamage * 2f +
                definition.BaseHealth * 0.35f +
                definition.SkillPower * 1.5f;

            float levelMultiplier = 1f + ((safeLevel - 1) * 0.15f);
            float rarityMultiplier = GetRarityMultiplier(definition.Rarity);

            int cycles = Territories.TerritoryManager.Instance?.ActiveProgress?.Prestige?.PrestigeCount ?? 0;
            return Mathf.RoundToInt(basePower * levelMultiplier * rarityMultiplier *
                TerritoryPrestigeProgressData.HeroMultiplier(cycles));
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

        private static float GetRarityMultiplier(HeroRarity rarity)
        {
            switch (rarity)
            {
                case HeroRarity.Common:
                    return 1f;

                case HeroRarity.Rare:
                    return 1.35f;

                case HeroRarity.Epic:
                    return 1.75f;

                case HeroRarity.Legendary:
                    return 2.25f;

                default:
                    return 1f;
            }
        }
    }
}
