namespace IdleHeroFortress.Core.Events
{
    public readonly struct BuildingLevelChangedEvent
    {
        public readonly string BuildingId;
        public readonly int PreviousLevel;
        public readonly int NewLevel;

        public BuildingLevelChangedEvent(string buildingId, int previousLevel, int newLevel)
        {
            BuildingId = buildingId;
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
        }
    }
}
