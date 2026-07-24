using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Rarity;
using UnityEngine;

namespace IdleHeroFortress.Loot
{
    [CreateAssetMenu(fileName = "LootDefinition", menuName = "Idle Hero Fortress/Loot/Loot Definition")]
    public sealed class LootDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string lootId;
        [SerializeField] private string displayName;
        [TextArea]
        [SerializeField] private string description;

        [Header("Payload")]
        [SerializeField] private LootType lootType = LootType.Resource;
        [SerializeField] private EquipmentDefinition equipmentDefinition;
        [SerializeField] private ResourceType resourceType = ResourceType.Gold;
        [SerializeField] private string customPayloadId;

        [Header("Equipment Rarity")]
        [Tooltip("Optional. When assigned, each granted equipment instance rolls its rarity from this profile.")]
        [SerializeField] private EquipmentRarityProfile equipmentRarityProfile;

        [Header("Presentation")]
        [SerializeField] private Sprite icon;

        public string LootId => lootId;
        public string DisplayName => displayName;
        public string Description => description;
        public LootType LootType => lootType;
        public EquipmentDefinition EquipmentDefinition => equipmentDefinition;
        public ResourceType ResourceType => resourceType;
        public string CustomPayloadId => customPayloadId;
        public EquipmentRarityProfile EquipmentRarityProfile => equipmentRarityProfile;
        public Sprite Icon => icon;

        public bool IsValid
        {
            get
            {
                if (string.IsNullOrWhiteSpace(lootId) || lootType == LootType.None)
                    return false;

                if (lootType == LootType.Equipment)
                    return equipmentDefinition != null;

                if (lootType != LootType.Resource)
                    return !string.IsNullOrWhiteSpace(customPayloadId);

                return true;
            }
        }

        private void OnValidate()
        {
            lootId = lootId?.Trim();
            displayName = displayName?.Trim();
            customPayloadId = customPayloadId?.Trim();
        }
    }
}
