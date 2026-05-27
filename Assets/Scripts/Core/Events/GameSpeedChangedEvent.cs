namespace IdleHeroFortress.Core.Events
{
    public readonly struct GameSpeedChangedEvent
    {
        public readonly float PreviousSpeed;
        public readonly float NewSpeed;

        public GameSpeedChangedEvent(float previousSpeed, float newSpeed)
        {
            PreviousSpeed = previousSpeed;
            NewSpeed = newSpeed;
        }
    }
}