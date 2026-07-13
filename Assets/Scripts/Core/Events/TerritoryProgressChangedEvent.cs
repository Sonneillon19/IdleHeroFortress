namespace IdleHeroFortress.Core.Events
{
    public readonly struct TerritoryProgressChangedEvent
    {
        public readonly string TerritoryId;
        public readonly int CurrentWave;
        public readonly int HighestWaveReached;

        public TerritoryProgressChangedEvent(
            string territoryId,
            int currentWave,
            int highestWaveReached
        )
        {
            TerritoryId = territoryId;
            CurrentWave = currentWave;
            HighestWaveReached = highestWaveReached;
        }
    }
}
