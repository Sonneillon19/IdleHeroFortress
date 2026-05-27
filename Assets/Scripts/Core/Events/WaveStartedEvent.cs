namespace IdleHeroFortress.Core.Events
{
    public readonly struct WaveStartedEvent
    {
        public readonly int WaveNumber;

        public WaveStartedEvent(int waveNumber)
        {
            WaveNumber = waveNumber;
        }
    }
}