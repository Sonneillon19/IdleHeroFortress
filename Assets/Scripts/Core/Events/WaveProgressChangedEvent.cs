namespace IdleHeroFortress.Core.Events
{
    public readonly struct WaveProgressChangedEvent
    {
        public readonly int Wave;
        public readonly int ProcessedEnemies;
        public readonly int RequiredEnemies;
        public readonly int RemainingEnemies;

        public WaveProgressChangedEvent(
            int wave,
            int processedEnemies,
            int requiredEnemies,
            int remainingEnemies
        )
        {
            Wave = wave;
            ProcessedEnemies = processedEnemies;
            RequiredEnemies = requiredEnemies;
            RemainingEnemies = remainingEnemies;
        }
    }
}
