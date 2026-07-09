using System;

namespace IdleHeroFortress.Progression
{
    [Serializable]
    public sealed class FortressRatingBreakdown
    {
        public int HeroRating;
        public int ArmyCombatPowerRating;
        public int ProducerRating;
        public int BuildingRating;
        public int WaveProgressRating;

        public int Total =>
            Math.Max(0, HeroRating) +
            Math.Max(0, ArmyCombatPowerRating) +
            Math.Max(0, ProducerRating) +
            Math.Max(0, BuildingRating) +
            Math.Max(0, WaveProgressRating);
    }
}
