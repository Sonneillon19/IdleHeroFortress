using System;
using System.Collections.Generic;
using System.Linq;

namespace IdleHeroFortress.Loot
{
    public sealed class LootGrantBatchReport
    {
        private readonly List<LootGrantResult> results;

        public IReadOnlyList<LootGrantResult> Results => results;
        public int ResultCount => results.Count;
        public int SuccessfulResultCount => results.Count(result => result.IsSuccess);
        public int PartialResultCount => results.Count(result => result.IsPartialSuccess);
        public int FailedResultCount => results.Count - SuccessfulResultCount - PartialResultCount;
        public int TotalGrantedAmount => results.Sum(result => result.GrantedAmount);
        public bool IsFullySuccessful => results.Count > 0 && FailedResultCount == 0 && PartialResultCount == 0;
        public bool GrantedAnything => results.Any(result => result.HasGrantedAnything);

        public LootGrantBatchReport(IEnumerable<LootGrantResult> grantResults)
        {
            results = grantResults?
                .Where(result => result != null)
                .ToList()
                ?? new List<LootGrantResult>();
        }

        public static LootGrantBatchReport Empty()
        {
            return new LootGrantBatchReport(Array.Empty<LootGrantResult>());
        }
    }
}
