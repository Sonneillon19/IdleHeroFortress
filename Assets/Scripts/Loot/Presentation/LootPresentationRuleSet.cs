using System;
using System.Collections.Generic;
using IdleHeroFortress.Equipment;
using UnityEngine;

namespace IdleHeroFortress.Loot.Presentation
{
    [CreateAssetMenu(fileName = "LootPresentationRuleSet", menuName = "Idle Hero Fortress/Loot/Presentation Rule Set")]
    public sealed class LootPresentationRuleSet : ScriptableObject
    {
        [Serializable]
        private sealed class LootTypeRule
        {
            public LootType lootType = LootType.Resource;
            public LootPresentationMode mode = LootPresentationMode.None;
            public LootPresentationPriority priority = LootPresentationPriority.Normal;
            public bool autoClose;
            [Min(0f)] public float autoCloseDelay = 2f;
        }

        [Serializable]
        private sealed class EquipmentRarityRule
        {
            public EquipmentRarity rarity = EquipmentRarity.Common;
            public LootPresentationMode mode = LootPresentationMode.Feed;
            public LootPresentationPriority priority = LootPresentationPriority.Normal;
            public bool autoClose;
            [Min(0f)] public float autoCloseDelay = 2f;
        }

        [Header("Fallback")]
        [SerializeField] private LootPresentationMode fallbackMode = LootPresentationMode.Feed;
        [SerializeField] private LootPresentationPriority fallbackPriority = LootPresentationPriority.Normal;

        [Header("Loot Type Rules")]
        [SerializeField] private List<LootTypeRule> lootTypeRules = new();

        [Header("Equipment Rarity Rules")]
        [SerializeField] private List<EquipmentRarityRule> equipmentRarityRules = new();

        public LootPresentationDecision Resolve(LootType lootType)
        {
            for (int index = 0; index < lootTypeRules.Count; index++)
            {
                LootTypeRule rule = lootTypeRules[index];
                if (rule != null && rule.lootType == lootType)
                    return new LootPresentationDecision(rule.mode, rule.priority, rule.autoClose, rule.autoCloseDelay);
            }

            return new LootPresentationDecision(fallbackMode, fallbackPriority);
        }

        public LootPresentationDecision ResolveEquipment(EquipmentRarity rarity)
        {
            for (int index = 0; index < equipmentRarityRules.Count; index++)
            {
                EquipmentRarityRule rule = equipmentRarityRules[index];
                if (rule != null && rule.rarity == rarity)
                    return new LootPresentationDecision(rule.mode, rule.priority, rule.autoClose, rule.autoCloseDelay);
            }

            return Resolve(LootType.Equipment);
        }
    }
}
