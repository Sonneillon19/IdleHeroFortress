using System;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Loot;
using UnityEngine;

namespace IdleHeroFortress.Loot.Presentation
{
    [Serializable]
    public sealed class LootPresentationRequest
    {
        public string RequestId { get; }
        public LootPresentationChannel Channel { get; }
        public LootPresentationPriority Priority { get; }
        public LootType LootType { get; }
        public string SourceId { get; }
        public string Title { get; }
        public string DisplayName { get; }
        public string Classification { get; }
        public string Details { get; }
        public int Amount { get; }
        public Sprite Icon { get; }
        public bool HasEquipmentRarity { get; }
        public EquipmentRarity EquipmentRarity { get; }
        public bool AutoClose { get; }
        public float AutoCloseDelay { get; }

        public LootPresentationRequest(
            LootPresentationChannel channel,
            LootPresentationPriority priority,
            LootType lootType,
            string sourceId,
            string title,
            string displayName,
            string classification,
            string details,
            int amount,
            Sprite icon,
            bool hasEquipmentRarity = false,
            EquipmentRarity equipmentRarity = EquipmentRarity.Common,
            string requestId = null,
            bool autoClose = false,
            float autoCloseDelay = 0f)
        {
            RequestId = string.IsNullOrWhiteSpace(requestId)
                ? Guid.NewGuid().ToString("N")
                : requestId.Trim();
            Channel = channel;
            Priority = priority;
            LootType = lootType;
            SourceId = sourceId?.Trim() ?? string.Empty;
            Title = string.IsNullOrWhiteSpace(title) ? "REWARD" : title.Trim();
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? "Unknown Reward" : displayName.Trim();
            Classification = classification?.Trim() ?? string.Empty;
            Details = details?.Trim() ?? string.Empty;
            Amount = Mathf.Max(1, amount);
            Icon = icon;
            HasEquipmentRarity = hasEquipmentRarity;
            EquipmentRarity = equipmentRarity;
            AutoClose = autoClose;
            AutoCloseDelay = Mathf.Max(0f, autoCloseDelay);
        }
    }
}
