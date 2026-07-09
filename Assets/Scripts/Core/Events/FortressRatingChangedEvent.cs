namespace IdleHeroFortress.Core.Events
{
    public readonly struct FortressRatingChangedEvent
    {
        public readonly int PreviousRating;
        public readonly int NewRating;
        public readonly int HighestRating;

        public int Difference => NewRating - PreviousRating;

        public FortressRatingChangedEvent(int previousRating, int newRating, int highestRating)
        {
            PreviousRating = previousRating;
            NewRating = newRating;
            HighestRating = highestRating;
        }
    }
}
