using IdleHeroFortress.Economy.ProductionPipeline;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct OfflineRewardClaimedEvent
    {
        public readonly ProductionReport Report;
        public readonly int Multiplier;

        public OfflineRewardClaimedEvent(ProductionReport report, int multiplier = 1)
        {
            Report = report;
            Multiplier = multiplier < 1 ? 1 : multiplier;
        }
    }
}
