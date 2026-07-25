using IdleHeroFortress.Equipment;
using UnityEngine;

namespace IdleHeroFortress.Loot.Presentation
{
    /// <summary>
    /// Development-only helper. Every command is routed through the active rule set,
    /// so it can validate None, Feed and RewardPopup without granting real loot.
    /// </summary>
    public sealed class LootPresentationDebugHarness : MonoBehaviour
    {
        [SerializeField] private Sprite testIcon;

        [ContextMenu("Rules/Resource (normally None)")]
        public void PresentResource()
        {
            Service?.DebugPresentLoot(LootType.Resource, "Debug Gold", 125, testIcon);
        }

        [ContextMenu("Rules/Material (normally Feed)")]
        public void PresentMaterial()
        {
            Service?.DebugPresentLoot(LootType.Material, "Debug Iron Ore", 3, testIcon);
        }

        [ContextMenu("Rules/Hero Shard")]
        public void PresentHeroShard()
        {
            Service?.DebugPresentLoot(LootType.HeroShard, "Debug Knight Shard", 5, testIcon);
        }

        [ContextMenu("Rules/Chest")]
        public void PresentChest()
        {
            Service?.DebugPresentLoot(LootType.Chest, "Debug Expedition Chest", 1, testIcon);
        }

        [ContextMenu("Equipment/Common")]
        public void PresentCommonEquipment()
        {
            Service?.DebugPresentEquipment(EquipmentRarity.Common, testIcon);
        }

        [ContextMenu("Equipment/Uncommon")]
        public void PresentUncommonEquipment()
        {
            Service?.DebugPresentEquipment(EquipmentRarity.Uncommon, testIcon);
        }

        [ContextMenu("Equipment/Rare")]
        public void PresentRareEquipment()
        {
            Service?.DebugPresentEquipment(EquipmentRarity.Rare, testIcon);
        }

        [ContextMenu("Equipment/Epic")]
        public void PresentEpicEquipment()
        {
            Service?.DebugPresentEquipment(EquipmentRarity.Epic, testIcon);
        }

        [ContextMenu("Equipment/Legendary")]
        public void PresentLegendaryEquipment()
        {
            Service?.DebugPresentEquipment(EquipmentRarity.Legendary, testIcon);
        }

        [ContextMenu("Equipment/Mythic")]
        public void PresentMythicEquipment()
        {
            Service?.DebugPresentEquipment(EquipmentRarity.Mythic, testIcon);
        }

        [ContextMenu("Scenarios/Feed Grouping")]
        public void PresentFeedGrouping()
        {
            for (int index = 0; index < 5; index++)
                Service?.DebugPresentLoot(LootType.Material, "Debug Iron Ore", 1, testIcon);
        }

        [ContextMenu("Scenarios/Mixed Queue")]
        public void PresentMixedQueue()
        {
            PresentRareEquipment();
            PresentLegendaryEquipment();
            PresentChest();
            PresentEpicEquipment();
        }

        private LootPresentationService Service
        {
            get
            {
                if (LootPresentationService.Instance == null)
                    Debug.LogWarning("[LootPresentationDebugHarness] LootPresentationService is not available.", this);

                return LootPresentationService.Instance;
            }
        }
    }
}
