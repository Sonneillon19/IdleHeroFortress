using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Economy.ProductionPipeline
{
    public static class ProductionReportBuilder
    {
        public static ProductionReport BuildProducerReport(
            ProducerDefinition definition,
            ProducerProgressData progress,
            float elapsedSeconds
        )
        {
            return BuildProducerReport(definition, progress, elapsedSeconds, true);
        }

        public static ProductionReport BuildProducerReport(
            ProducerDefinition definition,
            ProducerProgressData progress,
            float elapsedSeconds,
            bool updateRemainder
        )
        {
            ProductionReport report = new ProductionReport(elapsedSeconds);

            if (definition == null || progress == null || !progress.IsUnlocked || elapsedSeconds <= 0f)
                return report;

            float productionPerSecond = ProducerCalculator.GetProductionPerSecond(
                definition,
                progress.Level
            );

            float totalProduced = productionPerSecond * elapsedSeconds + progress.ProductionRemainder;
            int wholeAmount = Mathf.FloorToInt(totalProduced);

            if (updateRemainder)
                progress.ProductionRemainder = totalProduced - wholeAmount;

            if (wholeAmount <= 0)
                return report;

            report.AddEntry(new ProductionReportEntry(
                definition.ProducerId,
                definition.DisplayName,
                definition.BuildingId,
                definition.ResourceType,
                wholeAmount,
                elapsedSeconds,
                progress.Level,
                productionPerSecond
            ));

            return report;
        }
    }
}
