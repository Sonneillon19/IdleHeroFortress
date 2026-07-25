using IdleHeroFortress.Equipment;
using IdleHeroFortress.Loot.Presentation;
using UnityEngine;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct LootFeedEntryEvent
    {
        public string GroupKey { get; }
        public string DisplayName { get; }
        public int Amount { get; }
        public Sprite Icon { get; }
        public bool HasEquipmentRarity { get; }
        public EquipmentRarity EquipmentRarity { get; }
        public LootPresentationPriority Priority { get; }

        public LootFeedEntryEvent(
            string groupKey,
            string displayName,
            int amount,
            Sprite icon,
            LootPresentationPriority priority,
            bool hasEquipmentRarity = false,
            EquipmentRarity equipmentRarity = EquipmentRarity.Common)
        {
            GroupKey = groupKey ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Amount = Mathf.Max(1, amount);
            Icon = icon;
            Priority = priority;
            HasEquipmentRarity = hasEquipmentRarity;
            EquipmentRarity = equipmentRarity;
        }
    }
}
