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
                : BuildSeed(LootSeed(encounterContext), enemyId, defeatSequence);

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

        public static LootContext FromEncounterCompletion(
            EncounterRuntime encounter,
            string tableRole,
            float luckMultiplier = 1f)
        {
            EncounterContext encounterContext = encounter?.Context;
            string runtimeId = !string.IsNullOrWhiteSpace(encounter?.RuntimeId)
                ? encounter.RuntimeId
                : "unknown_encounter";
            string safeRole = string.IsNullOrWhiteSpace(tableRole)
                ? "Encounter"
                : tableRole.Trim();
            string sourceId = $"Encounter:{runtimeId}:{safeRole}";
            string territoryId = encounterContext?.TerritoryId;
            int wave = encounterContext?.WaveNumber ?? 0;
            bool isBoss = encounterContext?.IsBoss ?? false;
            int? seed = encounterContext == null
                ? null
                : BuildSeed(LootSeed(encounterContext), safeRole, 0x43A7);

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

        // Keep combat and the first expedition stable while rerolling boss loot after Renacer.
        private static int LootSeed(EncounterContext context) => context.BossLootCycle > 0
            ? BuildSeed(context.DeterministicSeed, "BossPrestige", context.BossLootCycle)
            : context.DeterministicSeed;

        private static int BuildSeed(int encounterSeed, string discriminator, int sequence)
        {
            unchecked
            {
                uint hash = 2166136261;
                hash = (hash ^ (uint)encounterSeed) * 16777619;
                hash = (hash ^ (uint)sequence) * 16777619;

                if (!string.IsNullOrEmpty(discriminator))
                {
                    for (int i = 0; i < discriminator.Length; i++)
                        hash = (hash ^ discriminator[i]) * 16777619;
                }

                return (int)hash;
            }
        }
    }
}
