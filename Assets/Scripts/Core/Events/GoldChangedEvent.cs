namespace IdleHeroFortress.Core.Events
{
    public readonly struct GoldChangedEvent
    {
        public readonly int PreviousGold;
        public readonly int NewGold;
        public readonly int Difference;

        public GoldChangedEvent(int previousGold, int newGold)
        {
            PreviousGold = previousGold;
            NewGold = newGold;
            Difference = newGold - previousGold;
        }
    }
}