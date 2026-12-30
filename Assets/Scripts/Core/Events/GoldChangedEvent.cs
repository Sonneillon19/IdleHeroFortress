namespace IdleHeroFortress.Core.Events
{
    public readonly struct GoldChangedEvent
    {
        public readonly long PreviousGold;
        public readonly long NewGold;
        public readonly long Difference;

        public GoldChangedEvent(long previousGold, long newGold)
        {
            PreviousGold = previousGold;
            NewGold = newGold;
            Difference = newGold - previousGold;
        }
    }
}
