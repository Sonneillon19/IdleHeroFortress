namespace IdleHeroFortress.Equipment.Recommendations
{
    public readonly struct EquipmentUpgradeEvaluation
    {
        public readonly int CandidateScore;
        public readonly int EquippedScore;
        public readonly int ScoreDifference;
        public readonly bool IsEquippedBySelectedHero;
        public readonly bool IsUpgrade;
        public readonly bool IsBestRecommendation;

        public EquipmentUpgradeEvaluation(
            int candidateScore,
            int equippedScore,
            bool isEquippedBySelectedHero,
            bool isBestRecommendation)
        {
            CandidateScore = candidateScore;
            EquippedScore = equippedScore;
            ScoreDifference = candidateScore - equippedScore;
            IsEquippedBySelectedHero = isEquippedBySelectedHero;
            IsUpgrade = !isEquippedBySelectedHero && ScoreDifference > 0;
            IsBestRecommendation = IsUpgrade && isBestRecommendation;
        }
    }
}
