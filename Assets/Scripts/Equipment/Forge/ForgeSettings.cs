using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Forge
{
    [CreateAssetMenu(fileName = "ForgeSettings", menuName = "Idle Hero Fortress/Equipment/Forge Settings")]
    public sealed class ForgeSettings : ScriptableObject
    {
        [Serializable]
        public sealed class RarityEconomyRule
        {
            public EquipmentRarity rarity = EquipmentRarity.Common;
            [Min(0.01f)] public float upgradeCostMultiplier = 1f;
            [Min(0)] public int salvageDustBase = 5;
            [Min(0)] public int salvageGoldBase;
        }

        [Header("Upgrade")]
        [Min(0)] [SerializeField] private int baseGoldCost = 100;
        [Min(0)] [SerializeField] private int goldCostPerLevel = 60;
        [Min(0)] [SerializeField] private int baseDustCost = 5;
        [Min(0)] [SerializeField] private int dustCostPerLevel = 3;
        [Min(0f)] [SerializeField] private float baseStatBonusPerLevel = 0.08f;

        [Header("Salvage")]
        [Min(0f)] [SerializeField] private float salvageLevelBonus = 0.20f;
        [SerializeField] private List<RarityEconomyRule> rarityRules = new();

        public float BaseStatBonusPerLevel => Mathf.Max(0f, baseStatBonusPerLevel);

        public int GetUpgradeGoldCost(int currentLevel, EquipmentRarity rarity)
        {
            int safeLevel = Mathf.Max(1, currentLevel);
            float raw = (baseGoldCost + goldCostPerLevel * (safeLevel - 1)) * GetRule(rarity).upgradeCostMultiplier;
            return Mathf.Max(0, Mathf.CeilToInt(raw));
        }

        public int GetUpgradeDustCost(int currentLevel, EquipmentRarity rarity)
        {
            int safeLevel = Mathf.Max(1, currentLevel);
            float raw = (baseDustCost + dustCostPerLevel * (safeLevel - 1)) * GetRule(rarity).upgradeCostMultiplier;
            return Mathf.Max(0, Mathf.CeilToInt(raw));
        }

        public int GetSalvageDust(int level, EquipmentRarity rarity)
        {
            RarityEconomyRule rule = GetRule(rarity);
            float multiplier = 1f + Mathf.Max(0, level - 1) * salvageLevelBonus;
            return Mathf.Max(0, Mathf.RoundToInt(rule.salvageDustBase * multiplier));
        }

        public int GetSalvageGold(int level, EquipmentRarity rarity)
        {
            RarityEconomyRule rule = GetRule(rarity);
            float multiplier = 1f + Mathf.Max(0, level - 1) * salvageLevelBonus;
            return Mathf.Max(0, Mathf.RoundToInt(rule.salvageGoldBase * multiplier));
        }

        private RarityEconomyRule GetRule(EquipmentRarity rarity)
        {
            if (rarityRules != null)
            {
                foreach (RarityEconomyRule rule in rarityRules)
                {
                    if (rule != null && rule.rarity == rarity)
                        return rule;
                }
            }

            return new RarityEconomyRule { rarity = rarity };
        }

        private void OnValidate()
        {
            baseGoldCost = Mathf.Max(0, baseGoldCost);
            goldCostPerLevel = Mathf.Max(0, goldCostPerLevel);
            baseDustCost = Mathf.Max(0, baseDustCost);
            dustCostPerLevel = Mathf.Max(0, dustCostPerLevel);
            baseStatBonusPerLevel = Mathf.Max(0f, baseStatBonusPerLevel);
            salvageLevelBonus = Mathf.Max(0f, salvageLevelBonus);
            rarityRules ??= new List<RarityEconomyRule>();
        }
    }
}
