using System;
using System.Collections.Generic;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Save
{
    [Serializable]
    public sealed class RenacerBalance
    {
        public BalanceCycle Current = new();
        public BalanceCycle Previous;
        public BossStall FirstStall;
        public long LifetimeLost;

        public void FinishCycle(int cycleNumber, int bestWave)
        {
            Current.Number = cycleNumber;
            Current.BestWave = bestWave;
            Previous = Current;
            Current = new BalanceCycle();
        }

        internal void RecordStall(SaveData save, TerritoryProgressData progress, HeroDatabase heroes,
            string source, double secondsIntoSimulation = 0)
        {
            if (Current.Stall?.BossWave > 0) return;

            var stall = new BossStall
            {
                Cycle = save.TotalPrestigeCount,
                Territory = progress.TerritoryId,
                BossWave = progress.BlockedBossWave,
                FarmWave = progress.FarmWave,
                Source = source,
                Seconds = Current.Seconds + secondsIntoSimulation,
                Gold = save.GetResourceAmount(ResourceType.Gold)
            };
            foreach (string id in save.Army.SelectedHeroIds)
            {
                var hero = heroes?.GetHeroById(id);
                stall.Heroes.Add(new BalanceLevel
                {
                    Name = hero?.HeroName ?? id,
                    Level = save.HeroProgress.Find(entry => entry?.HeroId == id)?.Level ?? 1
                });
            }

            var miners = ProducerSystem.Instance?.GetProducersByBuildingId("mine");
            if (miners != null)
            {
                foreach (var miner in miners)
                {
                    if (miner == null) continue;
                    var state = save.GetProducerProgress(miner.ProducerId);
                    if (state?.IsUnlocked != true) continue;
                    stall.Miners.Add(new BalanceLevel { Name = miner.DisplayName, Level = state.Level });
                    if (miner.ResourceType == ResourceType.Gold)
                        stall.GoldPerSecond += ProducerCalculator.GetProductionPerSecond(miner, state.Level);
                }
            }

            Current.Stall = stall;
            if (FirstStall == null || FirstStall.BossWave == 0) FirstStall = stall;
        }
    }

    [Serializable]
    public sealed class BalanceCycle
    {
        public int Number;
        public int BestWave;
        public double Seconds;
        public BossStall Stall;
        public long LiveLost;
        public long OfflineLost;
        public long QuickLost;
    }

    [Serializable]
    public sealed class BossStall
    {
        public int Cycle;
        public string Territory;
        public int BossWave;
        public int FarmWave;
        public string Source;
        public double Seconds;
        public long Gold;
        public float GoldPerSecond;
        public List<BalanceLevel> Heroes = new();
        public List<BalanceLevel> Miners = new();
    }

    [Serializable]
    public sealed class BalanceLevel
    {
        public string Name;
        public int Level;
    }
}
