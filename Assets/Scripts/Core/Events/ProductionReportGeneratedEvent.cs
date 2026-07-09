using IdleHeroFortress.Economy.ProductionPipeline;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct ProductionReportGeneratedEvent
    {
        public readonly ProductionReport Report;
        public readonly bool IsOfflineProduction;

        public ProductionReportGeneratedEvent(ProductionReport report, bool isOfflineProduction)
        {
            Report = report;
            IsOfflineProduction = isOfflineProduction;
        }
    }
}
