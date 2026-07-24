using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Rarity
{
    [CreateAssetMenu(fileName = "EquipmentRarityRuleSet", menuName = "Idle Hero Fortress/Equipment/Rarity/Rule Set")]
    public sealed class EquipmentRarityRuleSet : ScriptableObject
    {
        [SerializeField] private List<EquipmentRarityRule> rules = new();
        public IReadOnlyList<EquipmentRarityRule> Rules => rules;

        public EquipmentRarityRule GetRule(EquipmentRarity rarity)
        {
            if (rules == null) return null;
            foreach (EquipmentRarityRule rule in rules)
                if (rule != null && rule.Rarity == rarity) return rule;
            return null;
        }

        private void OnValidate()
        {
            rules ??= new List<EquipmentRarityRule>();
            HashSet<EquipmentRarity> seen = new();
            foreach (EquipmentRarityRule rule in rules)
                if (rule != null && !seen.Add(rule.Rarity))
                    Debug.LogError($"[EquipmentRarityRuleSet] Duplicate rule for {rule.Rarity}.", this);
        }
    }
}
