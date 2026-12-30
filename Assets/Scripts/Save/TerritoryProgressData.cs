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
        public int HighestWaveThisPrestigeCycle = 1;
        public bool HasStartedNewExpedition;
        public long GoldInvestedThisCycle;
        public long GoldRefund => GoldInvestedThisCycle / 4;

        internal void RecordGoldInvestment(long amount)
        {
            if (amount > 0)
                GoldInvestedThisCycle += Math.Min(amount, long.MaxValue - GoldInvestedThisCycle);
        }

        // Expedition loop state.
        public bool IsFarming;
        public int FarmWave = 1;
        public int BlockedBossWave;
        public int PendingRetryWave;
        public bool RequiresManualRetry => PendingRetryWave > 0;
        public int BossRetryCount;
        public int FarmVictoriesSinceBossFailure;

        // Permanent progression that belongs only to this territory.
        public TerritoryPrestigeProgressData Prestige = new();

        public void EnsureDefaults()
        {
            GoldInvestedThisCycle = Math.Max(0L, GoldInvestedThisCycle);
            CurrentWave = Math.Max(1, CurrentWave);
            HighestWaveReached = Math.Max(1, HighestWaveReached);
            HighestWaveThisPrestigeCycle = Math.Max(1, HighestWaveThisPrestigeCycle);
            FarmWave = Math.Max(1, FarmWave);
            BlockedBossWave = Math.Max(0, BlockedBossWave);
            BossRetryCount = Math.Max(0, BossRetryCount);
            FarmVictoriesSinceBossFailure = Math.Max(0, FarmVictoriesSinceBossFailure);
            Prestige ??= new TerritoryPrestigeProgressData();
            Prestige.EnsureDefaults();

            if (CurrentWave > HighestWaveReached)
                HighestWaveReached = CurrentWave;

            // Backward-compatible migration. Existing saves had no cycle record, so
            // the historical/current wave becomes the first cycle's best wave.
            if (!HasStartedNewExpedition && HighestWaveThisPrestigeCycle <= 1 && Prestige.PrestigeCount == 0)
                HighestWaveThisPrestigeCycle = Math.Max(CurrentWave, HighestWaveReached);
            else
                HighestWaveThisPrestigeCycle = Math.Max(HighestWaveThisPrestigeCycle, CurrentWave);

            if (RequiresManualRetry)
            {
                IsFarming = true;
                BlockedBossWave = 0;
                CurrentWave = FarmWave = Math.Clamp(FarmWave, 1, Math.Max(1, PendingRetryWave - 1));
            }
            else if (!IsFarming)
            {
                FarmWave = Math.Max(1, HighestWaveReached);
                BlockedBossWave = 0;
                FarmVictoriesSinceBossFailure = 0;
            }
        }

        public void SetWaveProgress(int currentWave, int highestWaveReached)
        {
            CurrentWave = Math.Max(1, currentWave);
            HighestWaveReached = Math.Max(Math.Max(1, highestWaveReached), CurrentWave);
            HighestWaveThisPrestigeCycle = Math.Max(HighestWaveThisPrestigeCycle, CurrentWave);

            if (!IsFarming)
                FarmWave = Math.Max(1, HighestWaveReached);
        }

        public void RegisterWaveReached(int waveNumber)
        {
            int safeWave = Math.Max(1, waveNumber);
            CurrentWave = safeWave;
            HighestWaveReached = Math.Max(HighestWaveReached, safeWave);
            HighestWaveThisPrestigeCycle = Math.Max(HighestWaveThisPrestigeCycle, safeWave);
        }

        public void ResetExpedition()
        {
            GoldInvestedThisCycle = 0;
            HasStartedNewExpedition = true;
            CurrentWave = 1;
            HighestWaveThisPrestigeCycle = 1;
            IsFarming = false;
            FarmWave = 1;
            BlockedBossWave = 0;
            PendingRetryWave = 0;
            BossRetryCount = 0;
            FarmVictoriesSinceBossFailure = 0;
        }

        public void EnterBossFarm(int bossWave, int farmWave)
        {
            if (RequiresManualRetry) return;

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
            PendingRetryWave = 0;
            BossRetryCount = 0;
            FarmVictoriesSinceBossFailure = 0;
            FarmWave = safeWave;
            CurrentWave = safeWave;
        }

        public void RegisterFarmVictory()
        {
            if (IsFarming && FarmVictoriesSinceBossFailure < int.MaxValue)
                FarmVictoriesSinceBossFailure++;
        }

        public void EnterDefeatFarm(int defeatedWave)
        {
            // A second loss while farming must never replace the original challenge.
            int pending = RequiresManualRetry ? PendingRetryWave : Math.Max(defeatedWave, BlockedBossWave);
            int previous = Math.Max(1, defeatedWave - 1);
            CancelBossFarm(previous);
            PendingRetryWave = Math.Max(1, pending);
            IsFarming = true;
        }

        public bool TryResumeDefeatedWave()
        {
            if (!RequiresManualRetry) return false;
            CancelBossFarm(PendingRetryWave);
            return true;
        }

        public void AdvanceAfterVictory(int wave, bool boss, int victoriesBeforeRetry)
        {
            if (IsFarming && !boss)
            {
                RegisterFarmVictory();
                if (!RequiresManualRetry && FarmVictoriesSinceBossFailure >= Math.Max(1, victoriesBeforeRetry))
                    BeginBossRetry();
                return;
            }

            if (boss && IsFarming) ClearBossBlock(wave);
            RegisterWaveReached(wave + 1);
        }

        public void BeginBossRetry()
        {
            if (!IsFarming || BlockedBossWave <= 0)
                return;

            CurrentWave = BlockedBossWave;
            HighestWaveThisPrestigeCycle = Math.Max(HighestWaveThisPrestigeCycle, CurrentWave);
            FarmVictoriesSinceBossFailure = 0;
        }

        public void ClearBossBlock(int clearedBossWave)
        {
            int safeBossWave = Math.Max(1, clearedBossWave);
            IsFarming = false;
            BlockedBossWave = 0;
            PendingRetryWave = 0;
            BossRetryCount = 0;
            FarmVictoriesSinceBossFailure = 0;
            FarmWave = safeBossWave;
            CurrentWave = safeBossWave + 1;
            HighestWaveReached = Math.Max(HighestWaveReached, safeBossWave);
            HighestWaveThisPrestigeCycle = Math.Max(HighestWaveThisPrestigeCycle, safeBossWave);
        }
    }
}
