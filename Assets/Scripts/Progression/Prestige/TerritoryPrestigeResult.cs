namespace IdleHeroFortress.Progression.Prestige
{
    public readonly struct TerritoryPrestigeResult
    {
        public bool Success { get; }
        public TerritoryPrestigeFailureReason FailureReason { get; }
        public string TerritoryId { get; }
        public int CycleBestWave { get; }
        public long Reward { get; }
        public long NewCurrencyBalance { get; }
        public string Message { get; }

        private TerritoryPrestigeResult(
            bool success,
            TerritoryPrestigeFailureReason failureReason,
            string territoryId,
            int cycleBestWave,
            long reward,
            long newCurrencyBalance,
            string message)
        {
            Success = success;
            FailureReason = failureReason;
            TerritoryId = territoryId;
            CycleBestWave = cycleBestWave;
            Reward = reward;
            NewCurrencyBalance = newCurrencyBalance;
            Message = message;
        }

        public static TerritoryPrestigeResult Completed(
            string territoryId,
            int cycleBestWave,
            long reward,
            long newCurrencyBalance,
            string message)
        {
            return new TerritoryPrestigeResult(true, TerritoryPrestigeFailureReason.None,
                territoryId, cycleBestWave, reward, newCurrencyBalance, message);
        }

        public static TerritoryPrestigeResult Failed(
            TerritoryPrestigeFailureReason reason,
            string territoryId,
            string message)
        {
            return new TerritoryPrestigeResult(false, reason, territoryId, 0, 0L, 0L, message);
        }
    }
}
