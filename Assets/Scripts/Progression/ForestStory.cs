using System;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Progression
{
    // Zero is reserved for saves created before the opening story existed.
    public enum ForestChapter
    {
        Legacy, ChooseStarter, FirstPatrol, Training, Search, FirstRescue, SearchLast, LastRescue, Complete
    }

    internal static class ForestStory
    {
        internal const string TerritoryId = "forgotten_forest";
        internal const int TrainingGold = 100;
        internal const int RescueGems = 10;
        internal static readonly string[] Heroes = { "knight", "archer", "priest" };

        internal static bool IsChoice(ForestChapter chapter) =>
            chapter is ForestChapter.ChooseStarter or ForestChapter.FirstRescue or ForestChapter.LastRescue;

        internal static bool WaitingForPlayer(ForestChapter chapter) =>
            IsChoice(chapter) || chapter == ForestChapter.Training;

        internal static bool CanDraw(SaveData save, string heroId) =>
            save.UnlockedHeroes.Contains(heroId) || (heroId != "bastion" && !IsCompanion(heroId));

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

        internal static bool Recruit(SaveData save, string heroId)
        {
            if (!IsChoice(save.ForestChapter) || !IsCompanion(heroId) || save.UnlockedHeroes.Contains(heroId))
                return false;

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

            save.AddUnlockedHeroIfMissing(heroId);
            save.GetOrCreateHeroProgress(heroId);
            if (!save.Army.ContainsHero(heroId) && save.Army.SelectedHeroIds.Count < save.Army.MaxRosterSize)
                save.Army.SelectedHeroIds.Add(heroId);
            save.Army.RebuildCompatibilitySlots();
            return true;
        }
    }
}
