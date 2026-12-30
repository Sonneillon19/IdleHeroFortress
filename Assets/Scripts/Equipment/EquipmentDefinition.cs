using System.Collections.Generic;
using IdleHeroFortress.Equipment.Affixes;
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
        [SerializeField] private bool excludeFromChests;

        [Header("Progression")]
        [Min(1)]
        [SerializeField] private int maxLevel = 100;

        [Header("Stats")]
        [SerializeField] private List<EquipmentStatValue> baseStats = new();

        [Header("Random Affixes")]
        [Min(0)]
        [SerializeField] private int minimumAffixes;
        [Min(0)]
        [SerializeField] private int maximumAffixes;
        [SerializeField] private List<EquipmentAffixPoolEntry> affixPool = new();

        [Header("Presentation")]
        [SerializeField] private Sprite icon;

        public string EquipmentId => equipmentId;
        public string DisplayName => displayName;
        public string Description => description;
        public EquipmentSlot Slot => slot;
        public EquipmentRarity BaseRarity => baseRarity;
        public bool ExcludeFromChests => excludeFromChests;
        public int MaxLevel => Mathf.Max(1, maxLevel);
        public IReadOnlyList<EquipmentStatValue> BaseStats => baseStats;
        public int MinimumAffixes => Mathf.Clamp(minimumAffixes, 0, MaximumAffixes);
        public int MaximumAffixes => Mathf.Max(0, maximumAffixes);
        public IReadOnlyList<EquipmentAffixPoolEntry> AffixPool => affixPool;
        public Sprite Icon => icon;

        private void OnValidate()
        {
            equipmentId = equipmentId?.Trim();
            displayName = displayName?.Trim();
            maxLevel = Mathf.Max(1, maxLevel);
            baseStats ??= new List<EquipmentStatValue>();
            affixPool ??= new List<EquipmentAffixPoolEntry>();
            minimumAffixes = Mathf.Max(0, minimumAffixes);
            maximumAffixes = Mathf.Max(minimumAffixes, maximumAffixes);
        }
    }
}
