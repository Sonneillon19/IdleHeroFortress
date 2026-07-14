namespace IdleHeroFortress.Core.Events
{
    public readonly struct BossTimerChangedEvent
    {
        public float RemainingSeconds { get; }
        public float DurationSeconds { get; }
        public bool IsRunning { get; }

        public BossTimerChangedEvent(float remainingSeconds, float durationSeconds, bool isRunning)
        {
            RemainingSeconds = remainingSeconds;
            DurationSeconds = durationSeconds;
            IsRunning = isRunning;
        }
    }
}
