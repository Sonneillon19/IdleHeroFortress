using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Fortress;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression
{
    /// <summary>
    /// Centralized account-wide progress score.
    ///
    /// MVP rule: Fortress Rating is a readable progress metric, not a spendable resource
    /// and not a player level. It should reflect long-term account growth.
    /// </summary>
    public static class FortressRatingCalculator
    {
        private const int UnlockedHeroBaseRating = 75;
        private const int HeroLevelRating = 35;
        private const int ProducerUnlockRating = 80;
        private const int ProducerLevelRating = 25;
        private const int ProducerTierRating = 40;
        private const int ProductionBuildingUnlockRating = 100;
        private const int ProductionBuildingLevelRating = 50;
        private const int BestWaveRating = 30;

        public static FortressRatingBreakdown Calculate(
            SaveData saveData,
            HeroDatabase heroDatabase,
            ProducerDatabase producerDatabase,
            BuildingDatabase buildingDatabase
        )
        {
            FortressRatingBreakdown breakdown = new FortressRatingBreakdown();

            if (saveData == null)
                return breakdown;

            saveData.EnsureDefaults();

            breakdown.HeroRating = CalculateHeroRating(saveData, heroDatabase);
            breakdown.ArmyCombatPowerRating = CalculateArmyCombatPowerRating(saveData, heroDatabase);
            breakdown.ProducerRating = CalculateProducerRating(saveData, producerDatabase);
            breakdown.BuildingRating = CalculateBuildingRating(saveData, buildingDatabase);
            breakdown.WaveProgressRating = CalculateWaveProgressRating(saveData);

            return breakdown;
        }

        private static int CalculateHeroRating(SaveData saveData, HeroDatabase heroDatabase)
        {
            int rating = 0;

            if (saveData.UnlockedHeroes != null)
            {
                foreach (string heroId in saveData.UnlockedHeroes)
                {
                    if (string.IsNullOrWhiteSpace(heroId))
                        continue;

                    int level = GetHeroLevel(saveData, heroId);
                    int rarityBonus = GetHeroRarityBonus(heroDatabase != null ? heroDatabase.GetHeroById(heroId) : null);
                    rating += UnlockedHeroBaseRating + (Mathf.Max(1, level) * HeroLevelRating) + rarityBonus;
                }
            }

            return rating;
        }

        private static int CalculateArmyCombatPowerRating(SaveData saveData, HeroDatabase heroDatabase)
        {
            if (heroDatabase == null)
                return 0;

            ArmyData armyData = ArmyData.FromSaveData(saveData.Army);
            return CombatPowerCalculator.CalculateArmyPower(armyData, heroDatabase);
        }

        private static int CalculateProducerRating(SaveData saveData, ProducerDatabase producerDatabase)
        {
            int rating = 0;

            if (saveData.Producers == null)
                return rating;

            foreach (ProducerProgressData progress in saveData.Producers)
            {
                if (progress == null || string.IsNullOrWhiteSpace(progress.ProducerId))
                    continue;

                ProducerDefinition definition = producerDatabase != null
                    ? producerDatabase.GetById(progress.ProducerId)
                    : null;

                int tier = definition != null ? Mathf.Max(1, definition.Tier) : 1;
                int level = Mathf.Max(1, progress.Level);

                if (progress.IsUnlocked)
                    rating += ProducerUnlockRating + (tier * ProducerTierRating) + (level * ProducerLevelRating);
            }

            return rating;
        }

        private static int CalculateBuildingRating(SaveData saveData, BuildingDatabase buildingDatabase)
        {
            int rating = 0;

            if (saveData.ProductionBuildings != null)
            {
                foreach (ProductionBuildingProgressData progress in saveData.ProductionBuildings)
                {
                    if (progress == null || string.IsNullOrWhiteSpace(progress.BuildingId))
                        continue;

                    if (progress.IsUnlocked)
                        rating += ProductionBuildingUnlockRating + (Mathf.Max(1, progress.Level) * ProductionBuildingLevelRating);
                }
            }

            // The database parameter is intentionally reserved for future building categories,
            // unlock requirements and non-production building ratings.
            _ = buildingDatabase;

            return rating;
        }

        private static int CalculateWaveProgressRating(SaveData saveData)
        {
            int bestWave = saveData.CombatProgress != null
                ? Mathf.Max(1, saveData.CombatProgress.BestWaveReached)
                : Mathf.Max(1, saveData.CurrentStage);

            return bestWave * BestWaveRating;
        }

        private static int GetHeroLevel(SaveData saveData, string heroId)
        {
            HeroProgressData progress = saveData.GetOrCreateHeroProgress(heroId);
            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private static int GetHeroRarityBonus(HeroDefinition definition)
        {
            if (definition == null)
                return 0;

            switch (definition.Rarity)
            {
                case HeroRarity.Common:
                    return 0;
                case HeroRarity.Uncommon:
                    return 35;
                case HeroRarity.Rare:
                    return 75;
                case HeroRarity.Epic:
                    return 175;
                case HeroRarity.Legendary:
                    return 350;
                case HeroRarity.Prismatic:
                    return 500;
                default:
                    return 0;
            }
        }
    }
}
