namespace IdleHeroFortress.Core.Events
{
    public readonly struct ProducerLevelChangedEvent
    {
        public readonly string ProducerId;
        public readonly string BuildingId;
        public readonly int PreviousLevel;
        public readonly int NewLevel;

        public ProducerLevelChangedEvent(
            string producerId,
            string buildingId,
            int previousLevel,
            int newLevel
        )
        {
            ProducerId = producerId;
            BuildingId = buildingId;
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
        }
    }
}
