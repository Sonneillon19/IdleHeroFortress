using System;

namespace IdleHeroFortress.Save
{
    [Serializable]
    public sealed class TerritoryProgressData
    {
        public string TerritoryId;
        public bool IsUnlocked;
        public int CurrentWave = 1;
        public int HighestWaveReached = 1;

        public void EnsureDefaults()
        {
            CurrentWave = Math.Max(1, CurrentWave);
            HighestWaveReached = Math.Max(1, HighestWaveReached);

            if (CurrentWave > HighestWaveReached)
                HighestWaveReached = CurrentWave;
        }

        public void SetWaveProgress(int currentWave, int highestWaveReached)
        {
            CurrentWave = Math.Max(1, currentWave);
            HighestWaveReached = Math.Max(
                Math.Max(1, highestWaveReached),
                CurrentWave
            );
        }
    }
}
