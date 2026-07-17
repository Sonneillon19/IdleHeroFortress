using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Equipment
{
    [CreateAssetMenu(
        fileName = "EquipmentDefinition",
        menuName = "Idle Hero Fortress/Equipment/Equipment Definition")]
    public sealed class EquipmentDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string equipmentId;
        [SerializeField] private string displayName;
        [TextArea]
        [SerializeField] private string description;

        [Header("Classification")]
        [SerializeField] private EquipmentSlot slot = EquipmentSlot.Weapon;
        [SerializeField] private EquipmentRarity baseRarity = EquipmentRarity.Common;

        [Header("Progression")]
        [Min(1)]
        [SerializeField] private int maxLevel = 100;

        [Header("Stats")]
        [SerializeField] private List<EquipmentStatValue> baseStats = new();

        [Header("Presentation")]
        [SerializeField] private Sprite icon;

        public string EquipmentId => equipmentId;
        public string DisplayName => displayName;
        public string Description => description;
        public EquipmentSlot Slot => slot;
        public EquipmentRarity BaseRarity => baseRarity;
        public int MaxLevel => Mathf.Max(1, maxLevel);
        public IReadOnlyList<EquipmentStatValue> BaseStats => baseStats;
        public Sprite Icon => icon;

        private void OnValidate()
        {
            equipmentId = equipmentId?.Trim();
            displayName = displayName?.Trim();
            maxLevel = Mathf.Max(1, maxLevel);
            baseStats ??= new List<EquipmentStatValue>();
        }
    }
}
