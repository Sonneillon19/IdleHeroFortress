using System;
using System.Collections.Generic;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Loot
{
    public sealed class LootResolver
    {
        public IReadOnlyList<LootResult> Resolve(LootTable table, LootContext context, SaveData victorySave = null)
        {
            List<LootResult> results = new();
            if (table == null || context == null)
                return results;

            Random random = context.Seed.HasValue
                ? new Random(context.Seed.Value)
                : new Random(Guid.NewGuid().GetHashCode());

            List<LootEntry> eligibleEntries = BuildEligibleEntries(table, context);
            if (eligibleEntries.Count == 0)
                return results;

            int rollCount = random.Next(table.MinimumRolls, table.MaximumRolls + 1);

            if (table.SelectionMode == LootSelectionMode.IndependentChance)
            {
                ResolveIndependent(table, context, eligibleEntries, rollCount, random, results, victorySave);
                return results;
            }

            ResolveWeighted(table, context, eligibleEntries, rollCount, random, results);
            return results;
        }

        private static List<LootEntry> BuildEligibleEntries(LootTable table, LootContext context)
        {
            List<LootEntry> eligible = new();
            IReadOnlyList<LootEntry> entries = table.Entries;

            if (entries == null)
                return eligible;

            for (int index = 0; index < entries.Count; index++)
            {
                LootEntry entry = entries[index];
                if (entry != null && entry.IsEligible(context))
                    eligible.Add(entry);
            }

            return eligible;
        }

        private static void ResolveWeighted(
            LootTable table,
            LootContext context,
            List<LootEntry> eligible,
            int rollCount,
            Random random,
            List<LootResult> results)
        {
            List<LootEntry> pool = new(eligible);

            for (int rollIndex = 0; rollIndex < rollCount && pool.Count > 0; rollIndex++)
            {
                LootEntry selected = WeightedRandom.Select(
                    pool,
                    entry => entry.Weight * Math.Max(0f, context.LuckMultiplier),
                    random);

                if (selected == null)
                    break;

                if (random.NextDouble() <= selected.DropChance)
                    results.Add(CreateResult(selected, table.TableId, rollIndex, random));

                if (!table.AllowDuplicateResults)
                    pool.Remove(selected);
            }
        }

        private static void ResolveIndependent(
            LootTable table,
            LootContext context,
            List<LootEntry> eligible,
            int rollCount,
            Random random,
            List<LootResult> results,
            SaveData victorySave)
        {
            HashSet<LootDefinition> grantedDefinitions = new();

            for (int rollIndex = 0; rollIndex < rollCount; rollIndex++)
            {
                for (int entryIndex = 0; entryIndex < eligible.Count; entryIndex++)
                {
                    LootEntry entry = eligible[entryIndex];
                    if (!table.AllowDuplicateResults && grantedDefinitions.Contains(entry.LootDefinition))
                        continue;

                    double adjustedChance = Math.Min(1d, entry.DropChance * Math.Max(0f, context.LuckMultiplier));
                    bool firstVictory = victorySave != null && entry.GuaranteeFirstVictory &&
                        !victorySave.HasFirstVictoryEquipment(entry.LootDefinition.EquipmentDefinition.EquipmentId);
                    if (random.NextDouble() > adjustedChance && !firstVictory)
                        continue;

                    results.Add(CreateResult(entry, table.TableId, rollIndex, random, firstVictory));
                    grantedDefinitions.Add(entry.LootDefinition);
                }
            }
        }

        private static LootResult CreateResult(LootEntry entry, string tableId, int rollIndex, Random random, bool firstVictory = false)
        {
            int amount = random.Next(entry.MinimumAmount, entry.MaximumAmount + 1);
            return new LootResult(entry.LootDefinition, amount, tableId, rollIndex, firstVictory);
        }
    }
}
