using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Rarity
{
    [CreateAssetMenu(fileName = "EquipmentRarityProfile", menuName = "Idle Hero Fortress/Equipment/Rarity/Rarity Profile")]
    public sealed class EquipmentRarityProfile : ScriptableObject
    {
        [Header("Weighted Rarities")]
        [SerializeField] private List<EquipmentRarityWeight> entries = new();

        [Header("Fallback")]
        [Tooltip("When no valid profile entry exists, use Drop Weight from the InventoryService rarity rule set.")]
        [SerializeField] private bool useRuleSetWeightsWhenEmpty = true;

        public IReadOnlyList<EquipmentRarityWeight> Entries => entries;
        public bool UseRuleSetWeightsWhenEmpty => useRuleSetWeightsWhenEmpty;

        public EquipmentRarity Roll(
            EquipmentRarityRuleSet ruleSet,
            int seed,
            EquipmentRarity fallbackRarity)
        {
            List<WeightedCandidate> candidates = BuildProfileCandidates();
            if (candidates.Count == 0 && useRuleSetWeightsWhenEmpty)
                candidates = BuildRuleSetCandidates(ruleSet);

            if (candidates.Count == 0)
                return fallbackRarity;

            double totalWeight = 0d;
            for (int index = 0; index < candidates.Count; index++)
                totalWeight += candidates[index].Weight;

            if (totalWeight <= 0d)
                return fallbackRarity;

            System.Random random = new(seed);
            double roll = random.NextDouble() * totalWeight;
            double cumulative = 0d;

            for (int index = 0; index < candidates.Count; index++)
            {
                cumulative += candidates[index].Weight;
                if (roll < cumulative)
                    return candidates[index].Rarity;
            }

            return candidates[candidates.Count - 1].Rarity;
        }

        private List<WeightedCandidate> BuildProfileCandidates()
        {
            List<WeightedCandidate> candidates = new();
            if (entries == null)
                return candidates;

            HashSet<EquipmentRarity> seen = new();
            for (int index = 0; index < entries.Count; index++)
            {
                EquipmentRarityWeight entry = entries[index];
                if (entry == null || !entry.IsValid || !seen.Add(entry.Rarity))
                    continue;

                candidates.Add(new WeightedCandidate(entry.Rarity, entry.Weight));
            }

            return candidates;
        }

        private static List<WeightedCandidate> BuildRuleSetCandidates(EquipmentRarityRuleSet ruleSet)
        {
            List<WeightedCandidate> candidates = new();
            if (ruleSet == null || ruleSet.Rules == null)
                return candidates;

            HashSet<EquipmentRarity> seen = new();
            IReadOnlyList<EquipmentRarityRule> rules = ruleSet.Rules;
            for (int index = 0; index < rules.Count; index++)
            {
                EquipmentRarityRule rule = rules[index];
                if (rule == null || rule.DropWeight <= 0f || !seen.Add(rule.Rarity))
                    continue;

                candidates.Add(new WeightedCandidate(rule.Rarity, rule.DropWeight));
            }

            return candidates;
        }

        private void OnValidate()
        {
            entries ??= new List<EquipmentRarityWeight>();
            HashSet<EquipmentRarity> seen = new();
            for (int index = 0; index < entries.Count; index++)
            {
                EquipmentRarityWeight entry = entries[index];
                if (entry != null && !seen.Add(entry.Rarity))
                    Debug.LogError($"[EquipmentRarityProfile] Duplicate rarity entry for {entry.Rarity}.", this);
            }
        }

        private readonly struct WeightedCandidate
        {
            public EquipmentRarity Rarity { get; }
            public float Weight { get; }

            public WeightedCandidate(EquipmentRarity rarity, float weight)
            {
                Rarity = rarity;
                Weight = Mathf.Max(0f, weight);
            }
        }
    }
}
