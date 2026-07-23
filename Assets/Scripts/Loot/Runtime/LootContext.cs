using System;

namespace IdleHeroFortress.Loot
{
    public sealed class LootContext
    {
        public string SourceId { get; }
        public string TerritoryId { get; }
        public int WaveIndex { get; }
        public bool IsBoss { get; }
        public float LuckMultiplier { get; }
        public int? Seed { get; }

        public LootContext(
            string sourceId,
            string territoryId = null,
            int waveIndex = 0,
            bool isBoss = false,
            float luckMultiplier = 1f,
            int? seed = null)
        {
            SourceId = string.IsNullOrWhiteSpace(sourceId) ? "Unknown" : sourceId.Trim();
            TerritoryId = territoryId?.Trim();
            WaveIndex = Math.Max(0, waveIndex);
            IsBoss = isBoss;
            LuckMultiplier = Math.Max(0f, luckMultiplier);
            Seed = seed;
        }

        public static LootContext Debug(int? seed = null)
        {
            return new LootContext("Debug", waveIndex: 1, seed: seed);
        }
    }
}
