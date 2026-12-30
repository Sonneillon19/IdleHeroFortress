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

        public long GetTotalForResource(ResourceType resourceType)
        {
            long total = 0;

            foreach (ProductionReportEntry entry in entries)
            {
                if (entry != null && entry.ResourceType == resourceType)
                    total += System.Math.Min(entry.GrossAmount, long.MaxValue - total);
            }

            return total;
        }

        public long GetTotalForBuilding(string buildingId, ResourceType resourceType)
        {
            long total = 0;

            if (string.IsNullOrWhiteSpace(buildingId))
                return total;

            foreach (ProductionReportEntry entry in entries)
            {
                if (entry == null)
                    continue;

                if (entry.BuildingId == buildingId && entry.ResourceType == resourceType)
                    total += System.Math.Min(entry.GrossAmount, long.MaxValue - total);
            }

            return total;
        }
    }
}
