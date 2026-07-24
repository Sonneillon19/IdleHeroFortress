namespace IdleHeroFortress.Equipment.Score
{
    public readonly struct EquipmentScoreBreakdown
    {
        public int FinalScore { get; }
        public float RawScore { get; }
        public float BaseScore { get; }
        public float LevelScore { get; }
        public float BaseStatsScore { get; }
        public float AffixStatsScore { get; }
        public float AffixCountScore { get; }
        public float AffixQualityScore { get; }
        public float RarityMultiplier { get; }
        public int AffixCount { get; }
        public float AverageAffixQuality { get; }

        public EquipmentScoreBreakdown(
            int finalScore,
            float rawScore,
            float baseScore,
            float levelScore,
            float baseStatsScore,
            float affixStatsScore,
            float affixCountScore,
            float affixQualityScore,
            float rarityMultiplier,
            int affixCount,
            float averageAffixQuality)
        {
            FinalScore = finalScore;
            RawScore = rawScore;
            BaseScore = baseScore;
            LevelScore = levelScore;
            BaseStatsScore = baseStatsScore;
            AffixStatsScore = affixStatsScore;
            AffixCountScore = affixCountScore;
            AffixQualityScore = affixQualityScore;
            RarityMultiplier = rarityMultiplier;
            AffixCount = affixCount;
            AverageAffixQuality = averageAffixQuality;
        }
    }
}
