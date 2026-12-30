using System;

namespace IdleHeroFortress.Progression
{
    [Serializable]
    public sealed class FortressRatingBreakdown
    {
        public int ProfileRating;
        public int EquipmentRating;

        public int Total =>
            Math.Max(0, ProfileRating) +
            Math.Max(0, EquipmentRating);
    }
}
