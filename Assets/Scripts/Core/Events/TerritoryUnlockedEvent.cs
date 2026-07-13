namespace IdleHeroFortress.Core.Events
{
    public readonly struct TerritoryUnlockedEvent
    {
        public readonly string TerritoryId;

        public TerritoryUnlockedEvent(string territoryId)
        {
            TerritoryId = territoryId;
        }
    }
}
