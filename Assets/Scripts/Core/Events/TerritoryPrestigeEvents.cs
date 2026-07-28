using IdleHeroFortress.Progression.Prestige;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct TerritoryPrestigeStartedEvent
    {
        public string TerritoryId { get; }
        public int CycleBestWave { get; }
        public long ExpectedReward { get; }

        public TerritoryPrestigeStartedEvent(string territoryId, int cycleBestWave, long expectedReward)
        {
            TerritoryId = territoryId;
            CycleBestWave = cycleBestWave;
            ExpectedReward = expectedReward;
        }
    }

    public readonly struct TerritoryPrestigeCompletedEvent
    {
        public TerritoryPrestigeResult Result { get; }
        public TerritoryPrestigeCompletedEvent(TerritoryPrestigeResult result) => Result = result;
    }

    public readonly struct TerritoryPrestigeCurrencyChangedEvent
    {
        public string TerritoryId { get; }
        public long PreviousAmount { get; }
        public long NewAmount { get; }

        public TerritoryPrestigeCurrencyChangedEvent(string territoryId, long previousAmount, long newAmount)
        {
            TerritoryId = territoryId;
            PreviousAmount = previousAmount;
            NewAmount = newAmount;
        }
    }
}
