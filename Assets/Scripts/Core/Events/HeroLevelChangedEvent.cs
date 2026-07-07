namespace IdleHeroFortress.Core.Events
{
    public readonly struct HeroLevelChangedEvent
    {
        public readonly string HeroId;
        public readonly int PreviousLevel;
        public readonly int NewLevel;

        public HeroLevelChangedEvent(string heroId, int previousLevel, int newLevel)
        {
            HeroId = heroId;
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
        }
    }
}
