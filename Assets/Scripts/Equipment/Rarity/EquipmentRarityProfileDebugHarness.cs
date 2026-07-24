using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Equipment.Services;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Rarity
{
    public sealed class EquipmentRarityProfileDebugHarness : MonoBehaviour
    {
        [SerializeField] private EquipmentDefinition equipmentDefinition;
        [SerializeField] private EquipmentRarityProfile rarityProfile;
        [Min(1)] [SerializeField] private int amount = 10;
        [SerializeField] private int seed = 12345;

        [ContextMenu("Grant Profile Test Equipment")]
        private void GrantProfileTestEquipment()
        {
            InventoryService inventory = InventoryService.Instance;
            if (inventory == null || equipmentDefinition == null || rarityProfile == null)
            {
                Debug.LogWarning("[EquipmentRarityProfileDebugHarness] Missing InventoryService, EquipmentDefinition, or profile.", this);
                return;
            }

            int count = Mathf.Max(1, amount);
            int[] rarityCounts = new int[System.Enum.GetValues(typeof(EquipmentRarity)).Length];
            EquipmentRarity[] rarities = (EquipmentRarity[])System.Enum.GetValues(typeof(EquipmentRarity));

            for (int index = 0; index < count; index++)
            {
                int itemSeed = EquipmentAffixGenerator.CombineSeed(seed, equipmentDefinition.EquipmentId, index);
                int raritySeed = EquipmentAffixGenerator.CombineSeed(itemSeed, "Rarity", index);
                int affixSeed = EquipmentAffixGenerator.CombineSeed(itemSeed, "Affixes", index);
                EquipmentRarity rarity = rarityProfile.Roll(
                    inventory.RarityRuleSet,
                    raritySeed,
                    equipmentDefinition.BaseRarity);

                if (inventory.Grant(equipmentDefinition, "RarityProfileDebug", affixSeed, rarity) == null)
                    continue;

                for (int rarityIndex = 0; rarityIndex < rarities.Length; rarityIndex++)
                {
                    if (rarities[rarityIndex] == rarity)
                    {
                        rarityCounts[rarityIndex]++;
                        break;
                    }
                }
            }

            System.Text.StringBuilder summary = new();
            for (int index = 0; index < rarities.Length; index++)
            {
                if (rarityCounts[index] <= 0)
                    continue;

                if (summary.Length > 0)
                    summary.Append(", ");
                summary.Append(rarities[index]).Append('=').Append(rarityCounts[index]);
            }

            Debug.Log($"[EquipmentRarityProfileDebugHarness] Granted {count} test items. {summary}", this);
        }
    }
}
