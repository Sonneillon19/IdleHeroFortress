using System;
using IdleHeroFortress.Equipment.Factory;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Progression
{
    // Zero is reserved for saves created before the opening story existed.
    public enum ForestChapter
    {
        Legacy, ChooseStarter, FirstPatrol, Training, Search, FirstRescue, SearchLast, LastRescue, Complete
    }

    public enum ForestGuide
    {
        Mine, MinerUpgrade, Formation, Equipment, Missions, Achievements, Shop, Boots
    }

    internal static class ForestStory
    {
        internal const string TerritoryId = "forgotten_forest";
        internal const int TrainingGold = 100;
        internal const int RescueGems = 10;
        internal const string PatrolBootsId = "forest_patrol_boots";
        internal static readonly string[] Heroes = { "knight", "archer", "priest" };

        internal static bool IsChoice(ForestChapter chapter) =>
            chapter is ForestChapter.ChooseStarter or ForestChapter.FirstRescue or ForestChapter.LastRescue;

        internal static bool WaitingForPlayer(ForestChapter chapter) =>
            IsChoice(chapter) || chapter == ForestChapter.Training;

        private const string GuardianId = "bastion";

        internal static bool ShopUnlocked(SaveData save) => save?.UnlockedHeroes.Contains(GuardianId) == true;

        internal static void RestoreProgress(SaveData save)
        {
            int highestWave = save.GetTerritoryProgress(TerritoryId)?.HighestWaveReached ?? 0;
            // Saves predating guaranteed drops only recorded the highest wave reached.
            if (highestWave > 20)
                save.AddProgressFlag(SaveData.FirstVictoryKey("forest_trunkbreaker_gauntlets"));

            // Older saves could pass the rescue without claiming the milestone.
            if (save.ForestChapter is ForestChapter.Legacy or ForestChapter.Complete &&
                !ShopUnlocked(save) && highestWave > 25)
                save.RecruitStoryHero(GuardianId);
        }

        internal static bool CanDraw(SaveData save, string heroId) =>
            save.UnlockedHeroes.Contains(heroId) || !IsCompanion(heroId);

        internal static bool IsCompanion(string heroId) => Array.IndexOf(Heroes, heroId) >= 0;

        internal static bool Advance(SaveData save, TerritoryProgressData progress)
        {
            if (save == null || progress?.TerritoryId != TerritoryId) return false;

            // Reaching wave N + 1 means wave N was cleared, including offline victories.
            int reached = progress.HighestWaveReached;
            if (save.ForestChapter == ForestChapter.FirstPatrol && reached > 1)
                save.ForestChapter = ForestChapter.Training;
            else if (save.ForestChapter == ForestChapter.Search && reached > 5)
                save.ForestChapter = ForestChapter.FirstRescue;
            else if (save.ForestChapter == ForestChapter.SearchLast && reached > 15)
                save.ForestChapter = ForestChapter.LastRescue;
            return WaitingForPlayer(save.ForestChapter);
        }

        internal static bool Recruit(SaveData save, string heroId, out EquipmentInstanceData boots)
        {
            boots = null;
            if (!IsChoice(save.ForestChapter) || !IsCompanion(heroId) || save.UnlockedHeroes.Contains(heroId))
                return false;

            if (save.ForestChapter == ForestChapter.FirstRescue)
            {
                var definition = EquipmentService.Instance?.Database?.GetById(PatrolBootsId);
                var inventory = InventoryService.Instance;
                if (definition == null || inventory == null) return false;
                boots = new EquipmentFactory(inventory.RarityRuleSet).Create(definition).ToSaveData();
                save.Equipment.Inventory.Add(boots);
            }

            bool starter = save.ForestChapter == ForestChapter.ChooseStarter;
            if (starter)
            {
                save.StarterHeroId = heroId;
                save.ForestChapter = ForestChapter.FirstPatrol;
            }
            else
            {
                save.ForestChapter = save.ForestChapter == ForestChapter.FirstRescue
                    ? ForestChapter.SearchLast : ForestChapter.Complete;
                save.CreditResource(Economy.Resources.ResourceType.Gems, RescueGems, out _);
            }

            save.RecruitStoryHero(heroId);
            return true;
        }
    }
}
