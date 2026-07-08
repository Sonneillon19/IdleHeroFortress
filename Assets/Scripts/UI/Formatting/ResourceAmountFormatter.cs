using System.Globalization;

namespace IdleHeroFortress.UI.Formatting
{
    /// <summary>
    /// Centralized number formatting for resource and production values.
    ///
    /// MVP rule: keep values readable without introducing a full large-number system yet.
    /// Hardening can later replace this with K/M/B/AA formatting or localized formats.
    /// </summary>
    public static class ResourceAmountFormatter
    {
        public static string FormatAmount(int amount)
        {
            return amount.ToString("N0", CultureInfo.InvariantCulture);
        }

        public static string FormatRate(float amountPerSecond)
        {
            if (amountPerSecond < 10f)
                return amountPerSecond.ToString("0.##", CultureInfo.InvariantCulture);

            if (amountPerSecond < 100f)
                return amountPerSecond.ToString("0.#", CultureInfo.InvariantCulture);

            return amountPerSecond.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
