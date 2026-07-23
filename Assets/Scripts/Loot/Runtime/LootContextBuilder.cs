using IdleHeroFortress.Enemies;
using IdleHeroFortress.Gameplay.Encounters;

namespace IdleHeroFortress.Loot
{
    public static class LootContextBuilder
    {
        public static LootContext FromEnemyDefeat(
            EnemyDefinition enemy,
            EncounterRuntime encounter,
            int defeatSequence,
            float luckMultiplier = 1f)
        {
            EncounterContext encounterContext = encounter?.Context;
            string enemyId = enemy != null && !string.IsNullOrWhiteSpace(enemy.EnemyId)
                ? enemy.EnemyId
                : "unknown_enemy";
            string sourceId = $"Enemy:{enemyId}";
            string territoryId = encounterContext?.TerritoryId;
            int wave = encounterContext?.WaveNumber ?? 0;
            bool isBoss = enemy != null && enemy.IsBoss;

            if (encounterContext != null)
                isBoss |= encounterContext.IsBoss;

            int? seed = encounterContext == null
                ? null
                : BuildSeed(encounterContext.DeterministicSeed, enemyId, defeatSequence);

            float territoryDropMultiplier = encounterContext?.ResourceDropMultiplier ?? 1f;
            float finalLuck = System.Math.Max(0f, luckMultiplier * territoryDropMultiplier);

            return new LootContext(
                sourceId,
                territoryId,
                wave,
                isBoss,
                finalLuck,
                seed);
        }

        private static int BuildSeed(int encounterSeed, string enemyId, int sequence)
        {
            unchecked
            {
                uint hash = 2166136261;
                hash = (hash ^ (uint)encounterSeed) * 16777619;
                hash = (hash ^ (uint)sequence) * 16777619;

                if (!string.IsNullOrEmpty(enemyId))
                {
                    for (int i = 0; i < enemyId.Length; i++)
                        hash = (hash ^ enemyId[i]) * 16777619;
                }

                return (int)hash;
            }
        }
    }
}
