namespace IdleHeroFortress.Core.Events
{
    public readonly struct BossTimerChangedEvent
    {
        public float RemainingSeconds { get; }
        public float DurationSeconds { get; }
        public bool IsRunning { get; }
        public string BossName { get; }

        public BossTimerChangedEvent(float remainingSeconds, float durationSeconds, bool isRunning, string bossName = null)
        {
            RemainingSeconds = remainingSeconds;
            DurationSeconds = durationSeconds;
            IsRunning = isRunning;
            BossName = bossName;
        }
    }
}
