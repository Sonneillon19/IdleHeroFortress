namespace IdleHeroFortress.Core.Events
{
    public readonly struct TerritoryChangedEvent
    {
        public readonly string PreviousTerritoryId;
        public readonly string NewTerritoryId;

        public TerritoryChangedEvent(string previousTerritoryId, string newTerritoryId)
        {
            PreviousTerritoryId = previousTerritoryId;
            NewTerritoryId = newTerritoryId;
        }
    }
}
