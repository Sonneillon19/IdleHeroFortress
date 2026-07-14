namespace IdleHeroFortress.Core.Events
{
    public readonly struct BossEscapedEvent
    {
        public string TerritoryId { get; }
        public int BossWave { get; }
        public int RetryCount { get; }

        public BossEscapedEvent(string territoryId, int bossWave, int retryCount)
        {
            TerritoryId = territoryId;
            BossWave = bossWave;
            RetryCount = retryCount;
        }
    }
}
