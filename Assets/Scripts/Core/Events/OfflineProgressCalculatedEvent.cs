using IdleHeroFortress.Economy.ProductionPipeline;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct OfflineProgressCalculatedEvent
    {
        public ProductionReport Report { get; }
        public float ActualOfflineSeconds { get; }
        public float RewardedOfflineSeconds { get; }
        public bool WasCapped { get; }

        public OfflineProgressCalculatedEvent(
            ProductionReport report,
            float actualOfflineSeconds,
            float rewardedOfflineSeconds,
            bool wasCapped
        )
        {
            Report = report;
            ActualOfflineSeconds = actualOfflineSeconds;
            RewardedOfflineSeconds = rewardedOfflineSeconds;
            WasCapped = wasCapped;
        }
    }
}
