using IdleHeroFortress.Equipment;
using UnityEngine;

namespace IdleHeroFortress.Loot.Presentation
{
    public sealed class LootPresentationDebugHarness : MonoBehaviour
    {
        [SerializeField] private Sprite testIcon;

        [ContextMenu("Enqueue Common Resource")]
        public void EnqueueCommonResource()
        {
            LootPresentationService.Instance?.Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                LootPresentationPriority.Normal,
                LootType.Resource,
                "Debug",
                "REWARD",
                "Gold x125",
                "Resource",
                "Added to your fortress treasury.",
                125,
                testIcon));
        }

        [ContextMenu("Enqueue Legendary Equipment")]
        public void EnqueueLegendaryEquipment()
        {
            LootPresentationService.Instance?.Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                LootPresentationPriority.High,
                LootType.Equipment,
                "Debug",
                "EQUIPMENT FOUND",
                "Iron Sword",
                "Weapon • Legendary • 3 Affixes • Power 128",
                "DMG +8\nAttack Speed +5%\nRange +0.2",
                1,
                testIcon,
                true,
                EquipmentRarity.Legendary));
        }

        [ContextMenu("Enqueue Three Rewards")]
        public void EnqueueThreeRewards()
        {
            EnqueueCommonResource();
            EnqueueLegendaryEquipment();
            LootPresentationService.Instance?.Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                LootPresentationPriority.Normal,
                LootType.Resource,
                "Debug",
                "REWARD",
                "Crystal x5",
                "Resource",
                "A rare fortress resource.",
                5,
                testIcon));
        }
    }
}
