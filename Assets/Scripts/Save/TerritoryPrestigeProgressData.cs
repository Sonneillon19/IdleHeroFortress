using System;
using System.Collections.Generic;

namespace IdleHeroFortress.Save
{
    [Serializable]
    public sealed class TerritoryPrestigeProgressData
    {
        public long UnspentCurrency;
        public long LifetimeCurrencyEarned;
        public int PrestigeCount;
        public static float HeroMultiplier(int cycles) => 1f + Math.Max(0, cycles) * 0.25f;
        public static float EnemyMultiplier(int cycles) => 1f + Math.Max(0, cycles) * 0.10f;
        public static float BossMultiplier(int cycles) => cycles > 0 ? 0.8f : 1f;
        public static float ProductionMultiplier(int cycles) => 1f + Math.Max(0, cycles) * 0.20f;
        public int HighestWaveBeforePrestige;
        public long LastRewardEarned;
        public long LastPrestigeUtcTicks;
        public List<TerritoryPrestigeUpgradeProgressData> Upgrades = new();

        public void EnsureDefaults()
        {
            UnspentCurrency = Math.Max(0L, UnspentCurrency);
            LifetimeCurrencyEarned = Math.Max(UnspentCurrency, LifetimeCurrencyEarned);
            PrestigeCount = Math.Max(0, PrestigeCount);
            HighestWaveBeforePrestige = Math.Max(1, HighestWaveBeforePrestige);
            LastRewardEarned = Math.Max(0L, LastRewardEarned);
            LastPrestigeUtcTicks = Math.Max(0L, LastPrestigeUtcTicks);
            Upgrades ??= new List<TerritoryPrestigeUpgradeProgressData>();

            for (int index = Upgrades.Count - 1; index >= 0; index--)
            {
                TerritoryPrestigeUpgradeProgressData progress = Upgrades[index];
                if (progress == null || string.IsNullOrWhiteSpace(progress.UpgradeId))
                {
                    Upgrades.RemoveAt(index);
                    continue;
                }

                progress.Level = Math.Max(0, progress.Level);
            }
        }

        public void RegisterPrestige(int cycleBestWave, long reward, long utcTicks)
        {
            int safeWave = Math.Max(1, cycleBestWave);
            long safeReward = Math.Max(0L, reward);

            UnspentCurrency += safeReward;
            LifetimeCurrencyEarned += safeReward;
            PrestigeCount++;
            HighestWaveBeforePrestige = Math.Max(HighestWaveBeforePrestige, safeWave);
            LastRewardEarned = safeReward;
            LastPrestigeUtcTicks = Math.Max(0L, utcTicks);
        }
    }

    [Serializable]
    public sealed class TerritoryPrestigeUpgradeProgressData
    {
        public string UpgradeId;
        public int Level;
    }
}
