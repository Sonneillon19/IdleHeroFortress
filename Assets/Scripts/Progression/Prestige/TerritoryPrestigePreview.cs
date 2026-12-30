namespace IdleHeroFortress.Progression.Prestige
{
    public readonly struct TerritoryPrestigePreview
    {
        public string TerritoryId { get; }
        public string TerritoryName { get; }
        public int CurrentWave { get; }
        public int CycleBestWave { get; }
        public int HistoricalBestWave { get; }
        public int PrestigeCount { get; }
        public long CurrentCurrency { get; }
        public long Reward { get; }
        public long GoldRefund { get; }
        public int NextRewardWave { get; }
        public bool CanPrestige { get; }
        public string CurrencyName { get; }

        public TerritoryPrestigePreview(
            string territoryId,
            string territoryName,
            int currentWave,
            int cycleBestWave,
            int historicalBestWave,
            int prestigeCount,
            long currentCurrency,
            long reward,
            long goldRefund,
            int nextRewardWave,
            bool canPrestige,
            string currencyName)
        {
            TerritoryId = territoryId;
            TerritoryName = territoryName;
            CurrentWave = currentWave;
            CycleBestWave = cycleBestWave;
            HistoricalBestWave = historicalBestWave;
            PrestigeCount = prestigeCount;
            CurrentCurrency = currentCurrency;
            Reward = reward;
            GoldRefund = goldRefund;
            NextRewardWave = nextRewardWave;
            CanPrestige = canPrestige;
            CurrencyName = currencyName;
        }
    }
}
