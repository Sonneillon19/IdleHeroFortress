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
        public long AmountProduced;
        // Older pending rewards stored the part above int.MaxValue separately.
        public long Overflow;
        public long GrossAmount => AmountProduced + Overflow;
        public float SecondsWorked;
        public int ProducerLevel;
        public float ProductionPerSecond;

        public ProductionReportEntry(
            string producerId,
            string producerName,
            string buildingId,
            ResourceType resourceType,
            long amountProduced,
            float secondsWorked,
            int producerLevel,
            float productionPerSecond
        )
        {
            ProducerId = producerId;
            ProducerName = producerName;
            BuildingId = buildingId;
            ResourceType = resourceType;
            SetGrossAmount(amountProduced);
            SecondsWorked = secondsWorked;
            ProducerLevel = producerLevel;
            ProductionPerSecond = productionPerSecond;
        }

        internal void SetGrossAmount(long amount)
        {
            AmountProduced = amount;
            Overflow = 0;
        }
    }
}
