namespace IdleHeroFortress.Core.Events
{
    public readonly struct HeroLevelChangedEvent
    {
        public readonly string HeroId;
        public readonly int PreviousLevel;
        public readonly int NewLevel;
        public readonly HeroProgressChangeReason Reason;

        public HeroLevelChangedEvent(string heroId, int previousLevel, int newLevel)
            : this(heroId, previousLevel, newLevel, HeroProgressChangeReason.Unknown)
        {
        }

        public HeroLevelChangedEvent(
            string heroId,
            int previousLevel,
            int newLevel,
            HeroProgressChangeReason reason
        )
        {
            HeroId = heroId;
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
            Reason = reason;
        }
    }
}
