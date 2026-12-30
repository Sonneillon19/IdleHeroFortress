using System;

namespace IdleHeroFortress.Progression
{
    public static class UpgradeBatch
    {
        public const int MaxCharacterLevel = 5000;
        public const int MaxQuantity = 1000;
        public static int Quantity { get; private set; } = 1;
        public static event Action Changed;

        // Leave the first 500 levels intact and make the final levels a long-term goal.
        internal static double LateGameMultiplier(int level)
        {
            const int earlyLevels = 500;
            double fraction = Math.Clamp((level - earlyLevels) / (double)(MaxCharacterLevel - earlyLevels), 0d, 1d);
            return 1d + 11d * fraction * fraction;
        }

        public static void Cycle()
        {
            Quantity = Quantity == MaxQuantity ? 1 : Quantity * 10;
            Changed?.Invoke();
        }

        public static int Count(int level, int maximum, int requested)
        {
            if (requested <= 0 || level >= maximum) return 0;
            return Math.Min(Math.Min(requested, MaxQuantity), maximum - level);
        }

        // Late-game batches may exceed the maximum gold balance even with a full wallet.
        internal static int CountWithinWallet(int level, int count, Func<int, int> price)
        {
            long total = 0;
            for (int i = 0; i < count; i++)
            {
                total += price(level + i);
                if (total > int.MaxValue) return i;
            }
            return count;
        }

        // Charge the rounded price of each level, just as for individual purchases.
        public static long Total(int level, int count, Func<int, long> price)
        {
            long total = 0;
            for (int i = 0; i < count; i++)
            {
                long cost = price(level + i);
                if (cost < 0 || cost > long.MaxValue - total) return long.MaxValue;
                total += cost;
            }
            return total;
        }
    }
}
