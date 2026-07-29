namespace IdleHeroFortress.Core.Events
{
    public readonly struct TerritoryMetaNodePurchasedEvent
    {
        public string TerritoryId { get; }
        public string NodeId { get; }
        public int PreviousLevel { get; }
        public int NewLevel { get; }
        public long Cost { get; }

        public TerritoryMetaNodePurchasedEvent(string territoryId, string nodeId, int previousLevel, int newLevel, long cost)
        {
            TerritoryId = territoryId;
            NodeId = nodeId;
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
            Cost = cost;
        }
    }

    public readonly struct MetaModifiersChangedEvent
    {
        public string TerritoryId { get; }
        public MetaModifiersChangedEvent(string territoryId) => TerritoryId = territoryId;
    }
}
