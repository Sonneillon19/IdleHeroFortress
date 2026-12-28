using System.Collections.Generic;
using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Economy.ProductionPipeline
{
    public sealed class ProductionReport
    {
        private readonly List<ProductionReportEntry> entries = new();

        public float DurationSeconds { get; private set; }
        public IReadOnlyList<ProductionReportEntry> Entries => entries;
        public bool HasProduction => entries.Count > 0;

        public ProductionReport(float durationSeconds)
        {
            DurationSeconds = durationSeconds;
        }

        public void AddEntry(ProductionReportEntry entry)
        {
            if (entry == null || entry.AmountProduced <= 0)
                return;

            entries.Add(entry);
        }

        public int GetTotalForResource(ResourceType resourceType)
        {
            return (int)System.Math.Min(int.MaxValue, GetGrossTotal(resourceType));
        }

        internal long GetGrossTotal(ResourceType resourceType)
        {
            long total = 0;

            foreach (ProductionReportEntry entry in entries)
            {
                if (entry != null && entry.ResourceType == resourceType)
                    total += entry.GrossAmount;
            }

            return total;
        }

        public int GetTotalForBuilding(string buildingId, ResourceType resourceType)
        {
            int total = 0;

            if (string.IsNullOrWhiteSpace(buildingId))
                return total;

            foreach (ProductionReportEntry entry in entries)
            {
                if (entry == null)
                    continue;

                if (entry.BuildingId == buildingId && entry.ResourceType == resourceType)
                    total = (int)System.Math.Min(int.MaxValue, (long)total + entry.AmountProduced);
            }

            return total;
        }
    }
}
