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