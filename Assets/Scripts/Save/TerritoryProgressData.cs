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

        // Expedition loop state.
        public bool IsFarming;
        public int FarmWave = 1;
        public int BlockedBossWave;
        public int BossRetryCount;
        public int FarmVictoriesSinceBossFailure;

        public void EnsureDefaults()
        {
            CurrentWave = Math.Max(1, CurrentWave);
            HighestWaveReached = Math.Max(1, HighestWaveReached);
            FarmWave = Math.Max(1, FarmWave);
            BlockedBossWave = Math.Max(0, BlockedBossWave);
            BossRetryCount = Math.Max(0, BossRetryCount);
            FarmVictoriesSinceBossFailure = Math.Max(0, FarmVictoriesSinceBossFailure);

            if (CurrentWave > HighestWaveReached)
                HighestWaveReached = CurrentWave;

            if (!IsFarming)
            {
                FarmWave = Math.Max(1, HighestWaveReached);
                BlockedBossWave = 0;
                FarmVictoriesSinceBossFailure = 0;
            }
        }

        public void SetWaveProgress(int currentWave, int highestWaveReached)
        {
            CurrentWave = Math.Max(1, currentWave);
            HighestWaveReached = Math.Max(
                Math.Max(1, highestWaveReached),
                CurrentWave
            );

            if (!IsFarming)
                FarmWave = Math.Max(1, HighestWaveReached);
        }

        public void EnterBossFarm(int bossWave, int farmWave)
        {
            int safeBossWave = Math.Max(2, bossWave);
            int safeFarmWave = Math.Max(1, Math.Min(farmWave, safeBossWave - 1));

            IsFarming = true;
            BlockedBossWave = safeBossWave;
            FarmWave = safeFarmWave;
            CurrentWave = safeFarmWave;
            BossRetryCount++;
            FarmVictoriesSinceBossFailure = 0;
        }

        public void CancelBossFarm(int resumeWave)
        {
            int safeWave = Math.Max(1, resumeWave);
            IsFarming = false;
            BlockedBossWave = 0;
            BossRetryCount = 0;
            FarmVictoriesSinceBossFailure = 0;
            FarmWave = safeWave;
            CurrentWave = safeWave;
        }

        public void RegisterFarmVictory()
        {
            if (IsFarming)
                FarmVictoriesSinceBossFailure++;
        }

        public void BeginBossRetry()
        {
            if (!IsFarming || BlockedBossWave <= 0)
                return;

            CurrentWave = BlockedBossWave;
            FarmVictoriesSinceBossFailure = 0;
        }

        public void ClearBossBlock(int clearedBossWave)
        {
            int safeBossWave = Math.Max(1, clearedBossWave);
            IsFarming = false;
            BlockedBossWave = 0;
            BossRetryCount = 0;
            FarmVictoriesSinceBossFailure = 0;
            FarmWave = safeBossWave;
            CurrentWave = safeBossWave + 1;
            HighestWaveReached = Math.Max(HighestWaveReached, safeBossWave);
        }
    }
}
