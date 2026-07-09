using System;
using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Economy.ProductionPipeline
{
    [Serializable]
    public sealed class ProductionReportEntry
    {
        public string ProducerId;
        public string ProducerName;
        public string BuildingId;
        public ResourceType ResourceType;
        public int AmountProduced;
        public float SecondsWorked;
        public int ProducerLevel;
        public float ProductionPerSecond;

        public ProductionReportEntry(
            string producerId,
            string producerName,
            string buildingId,
            ResourceType resourceType,
            int amountProduced,
            float secondsWorked,
            int producerLevel,
            float productionPerSecond
        )
        {
            ProducerId = producerId;
            ProducerName = producerName;
            BuildingId = buildingId;
            ResourceType = resourceType;
            AmountProduced = amountProduced;
            SecondsWorked = secondsWorked;
            ProducerLevel = producerLevel;
            ProductionPerSecond = productionPerSecond;
        }
    }
}
