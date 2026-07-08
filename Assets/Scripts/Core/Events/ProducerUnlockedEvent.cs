namespace IdleHeroFortress.Core.Events
{
    public readonly struct ProducerUnlockedEvent
    {
        public readonly string ProducerId;
        public readonly string BuildingId;

        public ProducerUnlockedEvent(string producerId, string buildingId)
        {
            ProducerId = producerId;
            BuildingId = buildingId;
        }
    }
}
