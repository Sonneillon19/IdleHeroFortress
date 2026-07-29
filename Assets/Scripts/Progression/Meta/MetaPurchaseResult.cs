namespace IdleHeroFortress.Progression.Meta
{
    public readonly struct MetaPurchaseResult
    {
        public bool Success { get; }
        public string Message { get; }
        public string TerritoryId { get; }
        public string NodeId { get; }
        public int NewLevel { get; }
        public long Cost { get; }

        private MetaPurchaseResult(bool success, string message, string territoryId, string nodeId, int newLevel, long cost)
        {
            Success = success;
            Message = message;
            TerritoryId = territoryId;
            NodeId = nodeId;
            NewLevel = newLevel;
            Cost = cost;
        }

        public static MetaPurchaseResult Completed(string territoryId, string nodeId, int newLevel, long cost, string message) =>
            new(true, message, territoryId, nodeId, newLevel, cost);

        public static MetaPurchaseResult Failed(string message, string territoryId = "", string nodeId = "") =>
            new(false, message, territoryId, nodeId, 0, 0L);
    }
}
