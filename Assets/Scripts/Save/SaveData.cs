using System;
using System.Collections.Generic;

namespace IdleHeroFortress.Save
{
    [Serializable]
    public sealed class SaveData
    {
        public int Gold;
        public int Gems;
        public int CurrentStage;

        public List<string> UnlockedHeroes = new();
        public List<HeroProgressData> HeroProgress = new();

        public ArmySaveData Army = new();

        public List<ProductionBuildingProgressData> ProductionBuildings = new();

        public float MasterVolume = 1f;
        public float MusicVolume = 1f;
        public float SfxVolume = 1f;

        public SaveData()
        {
            Gold = 0;
            Gems = 0;
            CurrentStage = 1;
            Army = new ArmySaveData();
        }

        public void EnsureDefaults()
        {
            UnlockedHeroes ??= new List<string>();
            HeroProgress ??= new List<HeroProgressData>();
            Army ??= new ArmySaveData();
            ProductionBuildings ??= new List<ProductionBuildingProgressData>();

            EnsureInitialHeroesUnlocked();

            Army.EnsureDefaults();
        }

        private void EnsureInitialHeroesUnlocked()
        {
            AddUnlockedHeroIfMissing("knight");
            AddUnlockedHeroIfMissing("archer");
            AddUnlockedHeroIfMissing("priest");
        }

        public void AddUnlockedHeroIfMissing(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return;

            UnlockedHeroes ??= new List<string>();

            if (!UnlockedHeroes.Contains(heroId))
                UnlockedHeroes.Add(heroId);
        }

        public HeroProgressData GetHeroProgress(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return null;

            EnsureDefaults();

            foreach (HeroProgressData progress in HeroProgress)
            {
                if (progress != null && progress.HeroId == heroId)
                    return progress;
            }

            return null;
        }

        public HeroProgressData GetOrCreateHeroProgress(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return null;

            EnsureDefaults();

            HeroProgressData progress = GetHeroProgress(heroId);

            if (progress != null)
                return progress;

            progress = new HeroProgressData
            {
                HeroId = heroId,
                Level = 1,
                MergeTier = 0,
                Experience = 0
            };

            HeroProgress.Add(progress);

            return progress;
        }

        public ProductionBuildingProgressData GetProductionBuildingProgress(string buildingId)
        {
            if (string.IsNullOrWhiteSpace(buildingId))
                return null;

            EnsureDefaults();

            foreach (ProductionBuildingProgressData progress in ProductionBuildings)
            {
                if (progress != null && progress.BuildingId == buildingId)
                    return progress;
            }

            return null;
        }

        public ProductionBuildingProgressData GetOrCreateProductionBuildingProgress(
            string buildingId,
            bool startsUnlocked
        )
        {
            if (string.IsNullOrWhiteSpace(buildingId))
                return null;

            EnsureDefaults();

            ProductionBuildingProgressData progress = GetProductionBuildingProgress(buildingId);

            if (progress != null)
                return progress;

            progress = new ProductionBuildingProgressData
            {
                BuildingId = buildingId,
                Level = 1,
                IsUnlocked = startsUnlocked,
                ProductionRemainder = 0f
            };

            ProductionBuildings.Add(progress);

            return progress;
        }
    }

    [Serializable]
    public sealed class HeroProgressData
    {
        public string HeroId;
        public int Level;
        public int MergeTier;
        public int Experience;
    }



    [Serializable]
    public sealed class ProductionBuildingProgressData
    {
        public string BuildingId;
        public int Level;
        public bool IsUnlocked;
        public float ProductionRemainder;
    }

    [Serializable]
    public sealed class ArmySaveData
    {
        public const int DefaultTeamSize = 5;

        public string ActiveFormationId = "default_5";
        public List<ArmySlotSaveData> ActiveSlots = new();

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(ActiveFormationId))
                ActiveFormationId = "default_5";

            ActiveSlots ??= new List<ArmySlotSaveData>();

            for (int i = ActiveSlots.Count - 1; i >= 0; i--)
            {
                if (ActiveSlots[i] == null)
                    ActiveSlots.RemoveAt(i);
            }

            for (int index = 0; index < DefaultTeamSize; index++)
            {
                if (GetSlot(index) == null)
                {
                    ActiveSlots.Add(new ArmySlotSaveData
                    {
                        SlotIndex = index,
                        HeroId = string.Empty,
                        Column = index,
                        Row = 0
                    });
                }
            }

            ActiveSlots.Sort((a, b) => a.SlotIndex.CompareTo(b.SlotIndex));
        }

        public ArmySlotSaveData GetSlot(int slotIndex)
        {
            if (ActiveSlots == null)
                return null;

            foreach (ArmySlotSaveData slot in ActiveSlots)
            {
                if (slot != null && slot.SlotIndex == slotIndex)
                    return slot;
            }

            return null;
        }
    }

    [Serializable]
    public sealed class ArmySlotSaveData
    {
        public int SlotIndex;
        public string HeroId;
        public int Column;
        public int Row;
        public bool Locked;

        public bool HasHero => !string.IsNullOrWhiteSpace(HeroId);
    }
}
