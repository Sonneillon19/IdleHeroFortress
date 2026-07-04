using System;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Heroes.Models
{
    /// <summary>
    /// Runtime-safe domain model that represents the player's state for a hero.
    /// This is intentionally separate from HeroDefinition and HeroUnit.
    /// </summary>
    [Serializable]
    public sealed class HeroState
    {
        public string HeroId { get; }
        public int Level { get; }
        public int MergeTier { get; }
        public int Experience { get; }
        public bool IsUnlocked { get; }
        public bool IsFavorite { get; }
        public bool IsEquipped { get; }

        public HeroState(
            string heroId,
            int level,
            int mergeTier,
            int experience,
            bool isUnlocked,
            bool isFavorite = false,
            bool isEquipped = false)
        {
            HeroId = heroId;
            Level = level;
            MergeTier = mergeTier;
            Experience = experience;
            IsUnlocked = isUnlocked;
            IsFavorite = isFavorite;
            IsEquipped = isEquipped;
        }

        public static HeroState FromSaveData(
            HeroProgressData progress,
            bool isUnlocked,
            bool isEquipped)
        {
            if (progress == null)
                return null;

            return new HeroState(
                progress.HeroId,
                progress.Level <= 0 ? 1 : progress.Level,
                progress.MergeTier,
                progress.Experience,
                isUnlocked,
                false,
                isEquipped);
        }
    }
}
