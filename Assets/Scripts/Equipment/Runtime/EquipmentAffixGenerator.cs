using System;
using System.Collections.Generic;
using IdleHeroFortress.Equipment.Affixes;

namespace IdleHeroFortress.Equipment.Runtime
{
    public static class EquipmentAffixGenerator
    {
        public static IReadOnlyList<EquipmentAffixRoll> Generate(EquipmentDefinition definition, int seed)
        {
            List<EquipmentAffixRoll> results = new();
            if (definition == null || definition.MaximumAffixes <= 0)
                return results;

            List<EquipmentAffixPoolEntry> candidates = new();
            IReadOnlyList<EquipmentAffixPoolEntry> pool = definition.AffixPool;
            for (int index = 0; index < pool.Count; index++)
            {
                EquipmentAffixPoolEntry entry = pool[index];
                if (entry != null && entry.IsValid && entry.Definition.SupportsSlot(definition.Slot))
                    candidates.Add(entry);
            }

            if (candidates.Count == 0)
                return results;

            Random random = new(seed);
            int minimum = Math.Min(definition.MinimumAffixes, candidates.Count);
            int maximum = Math.Min(definition.MaximumAffixes, candidates.Count);
            int count = minimum == maximum ? minimum : random.Next(minimum, maximum + 1);

            for (int rollIndex = 0; rollIndex < count && candidates.Count > 0; rollIndex++)
            {
                EquipmentAffixPoolEntry selected = SelectWeighted(candidates, random);
                if (selected == null)
                    break;

                EquipmentAffixDefinition affix = selected.Definition;
                double t = random.NextDouble();
                float value = affix.MinimumValue + ((affix.MaximumValue - affix.MinimumValue) * (float)t);
                results.Add(new EquipmentAffixRoll(affix.AffixId, affix.StatType, value));
                candidates.Remove(selected);
            }

            return results;
        }

        public static int CombineSeed(int baseSeed, string text, int index)
        {
            unchecked
            {
                int hash = baseSeed;
                hash = (hash * 397) ^ StableHash(text);
                hash = (hash * 397) ^ index;
                return hash;
            }
        }

        private static EquipmentAffixPoolEntry SelectWeighted(
            IReadOnlyList<EquipmentAffixPoolEntry> candidates,
            Random random)
        {
            double total = 0d;
            for (int index = 0; index < candidates.Count; index++)
                total += candidates[index].Weight;

            if (total <= 0d)
                return null;

            double roll = random.NextDouble() * total;
            double cumulative = 0d;
            for (int index = 0; index < candidates.Count; index++)
            {
                cumulative += candidates[index].Weight;
                if (roll < cumulative)
                    return candidates[index];
            }

            return candidates[candidates.Count - 1];
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                if (!string.IsNullOrEmpty(value))
                {
                    for (int index = 0; index < value.Length; index++)
                        hash = (hash * 31) + value[index];
                }

                return hash;
            }
        }
    }
}
