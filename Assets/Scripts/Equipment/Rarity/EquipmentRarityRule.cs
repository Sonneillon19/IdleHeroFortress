using System;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Rarity
{
    [Serializable]
    public sealed class EquipmentRarityRule
    {
        [SerializeField] private EquipmentRarity rarity = EquipmentRarity.Common;
        [Min(0)] [SerializeField] private int minimumAffixes;
        [Min(0)] [SerializeField] private int maximumAffixes = 1;
        [Range(0f, 1f)] [SerializeField] private float minimumRollQuality;
        [Range(0f, 1f)] [SerializeField] private float maximumRollQuality = 0.35f;
        [Min(0f)] [SerializeField] private float dropWeight = 1f;
        [Min(0f)] [SerializeField] private float salvageMultiplier = 1f;
        [Min(0f)] [SerializeField] private float forgeCostMultiplier = 1f;
        [Min(0f)] [SerializeField] private float reforgeCostMultiplier = 1f;
        [Min(0f)] [SerializeField] private float equipmentScoreMultiplier = 1f;
        [SerializeField] private Color displayColor = Color.white;

        public EquipmentRarity Rarity => rarity;
        public int MinimumAffixes => Mathf.Clamp(minimumAffixes, 0, MaximumAffixes);
        public int MaximumAffixes => Mathf.Max(0, maximumAffixes);
        public float MinimumRollQuality => Mathf.Clamp01(Mathf.Min(minimumRollQuality, maximumRollQuality));
        public float MaximumRollQuality => Mathf.Clamp01(Mathf.Max(minimumRollQuality, maximumRollQuality));
        public float DropWeight => Mathf.Max(0f, dropWeight);
        public float SalvageMultiplier => Mathf.Max(0f, salvageMultiplier);
        public float ForgeCostMultiplier => Mathf.Max(0f, forgeCostMultiplier);
        public float ReforgeCostMultiplier => Mathf.Max(0f, reforgeCostMultiplier);
        public float EquipmentScoreMultiplier => Mathf.Max(0f, equipmentScoreMultiplier);
        public Color DisplayColor => displayColor;
    }
}
