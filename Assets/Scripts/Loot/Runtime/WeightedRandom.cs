using System;
using System.Collections.Generic;

namespace IdleHeroFortress.Loot
{
    public static class WeightedRandom
    {
        public static T Select<T>(IReadOnlyList<T> candidates, Func<T, float> weightSelector, Random random)
        {
            if (candidates == null || candidates.Count == 0 || weightSelector == null || random == null)
                return default;

            double totalWeight = 0d;
            for (int index = 0; index < candidates.Count; index++)
                totalWeight += Math.Max(0d, weightSelector(candidates[index]));

            if (totalWeight <= 0d)
                return default;

            double roll = random.NextDouble() * totalWeight;
            double cumulative = 0d;

            for (int index = 0; index < candidates.Count; index++)
            {
                cumulative += Math.Max(0d, weightSelector(candidates[index]));
                if (roll < cumulative)
                    return candidates[index];
            }

            return candidates[candidates.Count - 1];
        }
    }
}
