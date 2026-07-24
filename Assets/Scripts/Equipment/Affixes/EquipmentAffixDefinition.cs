using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Affixes
{
    [CreateAssetMenu(
        fileName = "EquipmentAffixDefinition",
        menuName = "Idle Hero Fortress/Equipment/Affixes/Affix Definition")]
    public sealed class EquipmentAffixDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string affixId;
        [SerializeField] private string displayName;

        [Header("Stat")]
        [SerializeField] private EquipmentStatType statType = EquipmentStatType.None;
        [SerializeField] private float minimumValue = 1f;
        [SerializeField] private float maximumValue = 1f;

        [Header("Compatibility")]
        [SerializeField] private List<EquipmentSlot> allowedSlots = new();

        public string AffixId => affixId;
        public string DisplayName => displayName;
        public EquipmentStatType StatType => statType;
        public float MinimumValue => Mathf.Min(minimumValue, maximumValue);
        public float MaximumValue => Mathf.Max(minimumValue, maximumValue);
        public IReadOnlyList<EquipmentSlot> AllowedSlots => allowedSlots;

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(affixId) &&
            statType != EquipmentStatType.None &&
            MaximumValue > 0f;

        public bool SupportsSlot(EquipmentSlot slot)
        {
            if (allowedSlots == null || allowedSlots.Count == 0)
                return true;

            return allowedSlots.Contains(slot);
        }

        private void OnValidate()
        {
            affixId = affixId?.Trim();
            displayName = displayName?.Trim();
            allowedSlots ??= new List<EquipmentSlot>();

            if (maximumValue < minimumValue)
                (minimumValue, maximumValue) = (maximumValue, minimumValue);
        }
    }
}
