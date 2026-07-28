using System;
using UnityEngine;

namespace IdleHeroFortress.Progression.Prestige
{
    public static class TerritoryPrestigeRewardCalculator
    {
        public static long Calculate(int cycleBestWave, TerritoryPrestigeSettings settings)
        {
            if (settings == null || cycleBestWave < settings.SafeMinimumCycleWave)
                return 0L;

            double progressUnits = (double)cycleBestWave / settings.SafeWaveInterval;
            double curvedReward = Math.Pow(Math.Max(1d, progressUnits), settings.SafeRewardExponent);
            double capped = Math.Min(curvedReward, long.MaxValue);
            return Math.Max(settings.SafeMinimumReward, (long)Math.Floor(capped));
        }

        public static int FindNextWaveForHigherReward(int currentWave, TerritoryPrestigeSettings settings)
        {
            if (settings == null)
                return Mathf.Max(1, currentWave + 1);

            long currentReward = Calculate(currentWave, settings);
            int candidate = Mathf.Max(settings.SafeMinimumCycleWave, currentWave + 1);
            int safetyLimit = candidate + 100000;

            while (candidate < safetyLimit && Calculate(candidate, settings) <= currentReward)
                candidate++;

            return candidate;
        }
    }
}
