using System;
using System.Globalization;

namespace IdleHeroFortress.UI.Formatting
{
    /// <summary>
    /// Compact display for balances, prices, rewards and production rates.
    /// </summary>
    public static class ResourceAmountFormatter
    {
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi" };

        public static string FormatAmount(long amount)
        {
            if (amount > -1000 && amount < 1000)
                return amount.ToString(CultureInfo.InvariantCulture);

            return Compact(amount);
        }

        public static string FormatRate(float amountPerSecond)
        {
            if (Math.Abs(amountPerSecond) >= 1000f && Math.Abs(amountPerSecond) <= (float)decimal.MaxValue)
                return Compact((decimal)amountPerSecond);

            if (Math.Abs(amountPerSecond) < 10f)
                return amountPerSecond.ToString("0.##", CultureInfo.InvariantCulture);

            if (Math.Abs(amountPerSecond) < 100f)
                return amountPerSecond.ToString("0.#", CultureInfo.InvariantCulture);

            return Math.Truncate(amountPerSecond).ToString("0", CultureInfo.InvariantCulture);
        }

        private static string Compact(decimal amount)
        {
            int unit = 0;
            while (Math.Abs(amount) >= 1000 && unit < Suffixes.Length - 1)
            {
                amount /= 1000;
                unit++;
            }

            // Never display the next threshold before the balance actually reaches it.
            decimal display = Math.Truncate(amount * 100) / 100;
            return display.ToString("0.##", CultureInfo.InvariantCulture) + Suffixes[unit];
        }
    }
}
