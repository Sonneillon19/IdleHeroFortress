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

        public float MasterVolume = 1f;
        public float MusicVolume = 1f;
        public float SfxVolume = 1f;

        public SaveData()
        {
            Gold = 0;
            Gems = 0;
            CurrentStage = 1;
        }

        public HeroProgressData GetHeroProgress(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return null;

            foreach (HeroProgressData progress in HeroProgress)
            {
                if (progress != null && progress.HeroId == heroId)
                    return progress;
            }

            return null;
        }

        public HeroProgressData GetOrCreateHeroProgress(string heroId)
        {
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
    }

    [Serializable]
    public sealed class HeroProgressData
    {
        public string HeroId;
        public int Level;
        public int MergeTier;
        public int Experience;
    }

}