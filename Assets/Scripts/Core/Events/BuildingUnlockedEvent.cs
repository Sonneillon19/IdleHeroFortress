namespace IdleHeroFortress.Core.Events
{
    public readonly struct BuildingUnlockedEvent
    {
        public readonly string BuildingId;

        public BuildingUnlockedEvent(string buildingId)
        {
            BuildingId = buildingId;
        }
    }
}
