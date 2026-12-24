namespace IdleHeroFortress.Core.Events
{
    public readonly struct BossEscapedEvent
    {
        public string TerritoryId { get; }
        public int BossWave { get; }
        public int RetryCount { get; }
        public string BossName { get; }

        public BossEscapedEvent(string territoryId, int bossWave, int retryCount, string bossName = null)
        {
            TerritoryId = territoryId;
            BossWave = bossWave;
            RetryCount = retryCount;
            BossName = bossName;
        }
    }
}
